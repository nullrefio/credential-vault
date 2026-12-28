using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;
using Nullref.CredentialVault.Integrations.Licensing.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Services;

public interface IAttestationService
{
    /// <summary>Admin and staff: every attestation, including retired ones.</summary>
    [QueryMethod("Templates")]
    Task<ListItemsModel<AttestationTemplateModel>> GetTemplates();

    [CommandMethod("SaveTemplate")]
    Task<AttestationTemplateModel> UpdateTemplate(SaveAttestationTemplateModel model);

    /// <summary>The active attestations with where this clinician stands on each. Staff, or the clinician themselves.</summary>
    [QueryMethod]
    Task<ListItemsModel<ClinicianAttestationModel>> Get(Guid clinicianId);

    /// <summary>The clinician reads and signs; a CompetencyAttestation goes on file, Verified.</summary>
    [CommandMethod("Sign")]
    Task<ClinicianAttestationModel> CreateSignature(SignAttestationModel model);

    /// <summary>Staff ask a clinician to read and sign.</summary>
    [CommandMethod("Request")]
    Task<ClinicianAttestationModel> CreateRequest(RequestAttestationModel model);
}

[ScopedLifetime]
public class AttestationService : ServiceBase, IAttestationService
{
    private readonly INotificationService _notifications;
    private readonly ISignatureService _signatures;
    private readonly VerificationService _verification;

    public AttestationService(IServiceConfiguration serviceConfiguration, INotificationService notifications, ISignatureService signatures, VerificationService verification)
        : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
        _signatures = signatures.ThrowIfArgumentNull();
        _verification = verification.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<AttestationTemplateModel>> GetTemplates()
    {
        await GetCallerStaff();
        return await _context.AttestationTemplate
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }

    public async Task<AttestationTemplateModel> UpdateTemplate(SaveAttestationTemplateModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin);

        var clash = await _context.AttestationTemplate.AnyAsync(x => x.Name.ToLower() == model.Name.ToLower() && x.Id != model.AttestationTemplateId);
        if (clash)
            throw new EntityExistsException("An attestation with that name already exists.");

        DbEntity.AttestationTemplate entity;
        if (model.AttestationTemplateId is { } id)
        {
            entity = await _context.AttestationTemplate.FirstOrDefaultAsync(x => x.Id == id).ThrowIfNotFoundAsync(nameof(_context.AttestationTemplate));
            // Only a change of words asks clinicians to sign again; retiring or changing validity does not.
            if (entity.Body != model.Body)
                entity.Version++;
            entity.Name = model.Name;
        }
        else
        {
            entity = new DbEntity.AttestationTemplate { Name = model.Name };
            _context.AttestationTemplate.Add(entity);
        }

        entity.Body = model.Body;
        entity.ValidityMonths = model.ValidityMonths;
        entity.IsActive = model.IsActive;
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task<ListItemsModel<ClinicianAttestationModel>> Get(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);
        var items = await Standings(clinicianId);
        return items.ToListModel(new SearchCriteriaModel());
    }

    public async Task<ClinicianAttestationModel> CreateSignature(SignAttestationModel model)
    {
        model.Validate();
        var clinicianId = _userContextService.UserId;
        if (!await _context.Clinician.AnyAsync(x => x.Id == clinicianId))
            throw new ForbiddenException();
        var template = await _context.AttestationTemplate.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.AttestationTemplateId && x.IsActive)
            .ThrowIfNotFoundAsync(nameof(_context.AttestationTemplate));
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == clinicianId);

        var signature = await _signatures.Record(new SignatureRequest(clinicianId, "Attestation", template.Id, template.Version, template.Body,
            "I have read this statement and I agree to it. I agree to sign electronically by typing my name.", model.TypedName, model.DrawnSignaturePng), signedByStaff: false);

        var now = _dateService.CurrentDate;
        var expiry = template.ValidityMonths is { } months ? now.Date.AddMonths(months) : (DateTime?)null;
        var credential = await _context.Credential.FirstOrDefaultAsync(x => x.ClinicianId == clinicianId && x.Type == CredentialTypeConstants.CompetencyAttestation && x.SubType == template.Name);
        var kind = credential is null ? RevisionKindConstants.Created : RevisionKindConstants.Updated;
        if (credential is null)
        {
            credential = new DbEntity.Credential { ClinicianId = clinicianId, Type = CredentialTypeConstants.CompetencyAttestation, SubType = template.Name };
            _context.Credential.Add(credential);
        }

        credential.IssuingBody = "Signed by the clinician";
        credential.Number = ("AT-" + signature.Id.ToString("N")[..8]).ToUpperInvariant();
        credential.IssueDate = now.Date;
        credential.ExpiryDate = expiry;
        _context.CredentialRevision.Add(new DbEntity.CredentialRevision
        {
            CredentialId = credential.Id, ClinicianId = clinicianId, Kind = kind, RevisedTimestamp = now, Type = credential.Type, SubType = credential.SubType,
            IssuingBody = credential.IssuingBody, Number = credential.Number, IssueDate = credential.IssueDate, ExpiryDate = credential.ExpiryDate,
            ChangedByName = $"{clinician.FirstName} {clinician.LastName}".Trim(),
        });
        await _context.SaveChangesAsync();

        await _verification.Persist(credential, new LicenseCheckResult
        {
            Handled = true,
            Source = VerificationSourceConstants.ClinicianAttestation,
            Status = VerificationStatusConstants.Verified,
            Notes = $"Read and signed by the clinician on {now:yyyy-MM-dd} (version {template.Version}).",
        }, raiseAlert: false);

        return (await Standings(clinicianId)).Single(x => x.AttestationTemplateId == template.Id);
    }

    public async Task<ClinicianAttestationModel> CreateRequest(RequestAttestationModel model)
    {
        await GetCallerStaff(StaffRoleConstants.Recruiter, StaffRoleConstants.Credentialer);
        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.ClinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var template = await _context.AttestationTemplate.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.AttestationTemplateId && x.IsActive)
            .ThrowIfNotFoundAsync(nameof(_context.AttestationTemplate));

        await _notifications.SendAttestationRequest(clinician.Id, template.Id, template.Name);
        return (await Standings(clinician.Id)).Single(x => x.AttestationTemplateId == template.Id);
    }

    private async Task<List<ClinicianAttestationModel>> Standings(Guid clinicianId)
    {
        var today = _dateService.CurrentDate.Date;
        var templates = await _context.AttestationTemplate.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        var signatures = await _context.Signature.AsNoTracking().Where(x => x.ClinicianId == clinicianId && x.EntityType == "Attestation")
            .OrderByDescending(x => x.SignedTimestamp).ToListAsync();
        var credentials = await _context.Credential.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.Type == CredentialTypeConstants.CompetencyAttestation).ToListAsync();

        return templates.Select(t =>
        {
            var signature = signatures.FirstOrDefault(s => s.EntityId == t.Id);
            var credential = credentials.FirstOrDefault(c => c.SubType == t.Name);
            var standing = signature is null ? "NotSigned"
                : signature.Version != t.Version || (credential?.ExpiryDate is { } e && e < today) ? "Due"
                : "Signed";
            return new ClinicianAttestationModel
            {
                AttestationTemplateId = t.Id, Name = t.Name, Body = t.Body, Version = t.Version, Standing = standing,
                SignedTimestamp = signature?.SignedTimestamp.ToLocalDateTime(), ExpiryDate = credential?.ExpiryDate?.ToLocalDate(), SignatureId = signature?.Id,
            };
        }).ToList();
    }
}
