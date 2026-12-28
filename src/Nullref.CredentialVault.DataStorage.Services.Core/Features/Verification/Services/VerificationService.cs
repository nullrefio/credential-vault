using System.Security.Cryptography;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.Licensing.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;

public interface IVerificationService
{
    /// <summary>The credentialer's queue, ordered by expiry (soonest first, undated last) and then by when it was added.</summary>
    [QueryMethod("Queue")]
    Task<PaginatedResponseModel<VerificationQueueItemModel>> GetQueue(VerificationQueueQueryModel query);

    [QueryMethod("History")]
    Task<ListItemsModel<VerificationModel>> GetHistory(Guid credentialId);

    /// <summary>A person's result, recorded with who made it and the evidence.</summary>
    [CommandMethod]
    Task<VerificationModel> Record(RecordVerificationModel model);

    /// <summary>
    /// Tries an automated check (NpiData state-board data). Nothing is written when no automated source can check the
    /// credential; <see cref="AutomaticCheckResultModel.RequiresManual"/> then says a person must.
    /// </summary>
    [CommandMethod]
    Task<AutomaticCheckResultModel> RunAutomatic(Guid credentialId);
}

/// <summary>
/// The verification workflow. Rows in <c>verification</c> are append-only; every write is followed by
/// <see cref="ICredentialStatusService.Recompute"/>, the only place a credential's status changes.
/// </summary>
[ScopedLifetime]
public class VerificationService : ServiceBase, IVerificationService
{
    private readonly ICredentialStatusService _status;
    private readonly ILicenseVerifierSelector _selector;
    private readonly AlertService _alerts;

    public VerificationService(IServiceConfiguration serviceConfiguration, ICredentialStatusService status, ILicenseVerifierSelector selector, AlertService alerts)
        : base(serviceConfiguration)
    {
        _alerts = alerts.ThrowIfArgumentNull();
        _status = status.ThrowIfArgumentNull();
        _selector = selector.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<VerificationQueueItemModel>> GetQueue(VerificationQueueQueryModel query)
    {
        query.Validate();
        await GetCallerStaff();

        var now = _dateService.CurrentDate;
        var statuses = query.StatusFilter is { Count: > 0 } ? query.StatusFilter : Extensions.NeedsAttention.ToList();
        var types = query.TypeFilter is { Count: > 0 } ? query.TypeFilter : Extensions.Verifiable.ToList();

        var lambda = _context.Credential
            .AsNoTracking()
            .Where(x => x.DeletedAt == null && x.Clinician.DeletedAt == null && x.Clinician.IsActive)
            .Include(x => x.Clinician)
            .Where(x => statuses.Contains(x.Status) && types.Contains(x.Type))
            .WhereContainsCi(query.Search?.Trim(), x => x.Number, x => x.Clinician.LastName, x => x.Clinician.FirstName, x => x.Clinician.Npi);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        // Default order when the caller names none: soonest expiry first. (Whether ApplySort accepts this property name
        // and puts undated rows last is unverified; see AGENTS.md.)
        if (string.IsNullOrWhiteSpace(query.Order))
            query.Order = nameof(VerificationQueueItemModel.ExpiryDate);

        return await lambda
            .Mapper(query, x => x.ToQueueModel(now))
            .ApplySort()
            .ToPagedModel(cacher);
    }

    public async Task<ListItemsModel<VerificationModel>> GetHistory(Guid credentialId)
    {
        var credential = await _context.Credential
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == credentialId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Credential));

        await EnsureStaffOrSelf(credential.ClinicianId);

        var items = await _context.Verification
            .AsNoTracking()
            .Where(x => x.CredentialId == credentialId)
            .OrderByDescending(x => x.CheckedTimestamp)
            .ThenByDescending(x => x.CreatedTimestamp)
            .ToListAsync();

        return items.Select(x => x.ToModel()).ToListModel(new SearchCriteriaModel());
    }

    public async Task<VerificationModel> Record(RecordVerificationModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        var credential = await _context.Credential
            .Include(x => x.Clinician)
            .FirstOrDefaultAsync(x => x.Id == model.CredentialId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Credential));

        if (model.EvidenceDocumentId is { } evidenceId)
        {
            // Evidence must be this clinician's own file; otherwise a verification could cite someone else's document.
            var belongs = await _context.CredentialDocument
                .AnyAsync(x => x.Id == evidenceId && x.ClinicianId == credential.ClinicianId);
            if (!belongs) throw ValidationFailure.For(nameof(model.EvidenceDocumentId), "That file is not on this clinician's record.");
        }

        var result = await s_manual.Verify(new LicenseCheckRequest
        {
            CredentialId = credential.Id,
            ClinicianId = credential.ClinicianId,
            Npi = credential.Clinician.Npi,
            StateCode = credential.IssuingState ?? string.Empty,
            Number = credential.Number ?? string.Empty,
            LastName = credential.Clinician.LastName,
            Profession = credential.Clinician.Profession,
            SubType = credential.SubType,
            IsDemo = credential.Clinician.IsDemo,
            RecordedExpiryDate = credential.ExpiryDate,
            Manual = new ManualCheckInput
            {
                Status = model.Status,
                CheckedByUserId = caller.Id,
                EvidenceDocumentId = model.EvidenceDocumentId,
                Notes = model.Notes,
                ObservedExpiryDate = model.ObservedExpiryDate.ToDateTime(),
            },
        });

        var verification = await Persist(credential, result);
        return verification.ToModel();
    }

    public async Task<AutomaticCheckResultModel> RunAutomatic(Guid credentialId)
    {
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);
        return await RunAutomaticAsSystem(credentialId);
    }

    /// <summary>The automatic check with no caller check, for the monitoring sweeps, which act as the system.</summary>
    internal async Task<AutomaticCheckResultModel> RunAutomaticAsSystem(Guid credentialId)
    {
        var credential = await _context.Credential
            .Include(x => x.Clinician)
            .FirstOrDefaultAsync(x => x.Id == credentialId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Credential));

        var request = new LicenseCheckRequest
        {
            CredentialId = credential.Id,
            ClinicianId = credential.ClinicianId,
            Npi = credential.Clinician.Npi,
            StateCode = credential.IssuingState ?? string.Empty,
            Number = credential.Number ?? string.Empty,
            LastName = credential.Clinician.LastName,
            Profession = credential.Clinician.Profession,
            SubType = credential.SubType,
            IsDemo = credential.Clinician.IsDemo,
            RecordedExpiryDate = credential.ExpiryDate,
        };

        // Only licenses have an automated source today.
        var verifier = credential.Type == CredentialTypeConstants.StateLicense ? await _selector.Select(request) : null;
        if (verifier is null || verifier.Source == VerificationSourceConstants.Manual)
            return new AutomaticCheckResultModel { RequiresManual = true, Message = "No automated source can check this credential. A person needs to verify it." };

        var result = await verifier.Verify(request);
        if (!result.Handled)
            return new AutomaticCheckResultModel { RequiresManual = true, Message = "The automated source could not decide. A person needs to verify it." };

        var verification = await Persist(credential, result);
        return new AutomaticCheckResultModel { Verification = verification.ToModel(), Message = result.Source == VerificationSourceConstants.Nursys ? "Checked through Nursys." : "Checked against state-board data." };
    }

    /// <summary>
    /// Writes one verification row, applies an observed expiry date the issuer showed, and recomputes the status. Shared
    /// with the automatic check (step 9) so there is one path from a result to a row.
    /// </summary>
    internal async Task<DbEntity.Verification> Persist(DbEntity.Credential credential, LicenseCheckResult result, bool raiseAlert = true)
    {
        var notes = result.Notes;

        if (result.Status == VerificationStatusConstants.Verified
            && result.ObservedExpiryDate is { } observed
            && credential.ExpiryDate?.Date != observed.Date)
        {
            notes = $"{notes} Expiry on file changed from {credential.ExpiryDate:yyyy-MM-dd} to {observed:yyyy-MM-dd} to match the issuer.".Trim();
            credential.ExpiryDate = observed;
        }

        // Nursys is the authority on whether a nurse license is multistate, so a Nursys-verified license takes its answer.
        if (result.Source == VerificationSourceConstants.Nursys && result.Status == VerificationStatusConstants.Verified && result.IsMultistate is { } multistate)
        {
            credential.IsMultistate = multistate;
            credential.CompactJurisdiction = multistate ? (result.HomeState ?? credential.IssuingState)?.ToUpperInvariant() : null;
        }

        var verification = new DbEntity.Verification
        {
            CredentialId = credential.Id,
            Source = result.Source,
            Status = result.Status,
            CheckedTimestamp = _dateService.CurrentDate,
            CheckedByUserId = result.CheckedByUserId,
            EvidenceDocumentId = result.EvidenceDocumentId,
            RawResponseHash = result.RawResponseHash,
            Notes = notes,
        };
        _context.Verification.Add(verification);

        // A license Nursys has confirmed can be watched through e-Notify; the Nursys sweep does the enrolling. One row per license.
        if (result.Source == VerificationSourceConstants.Nursys && result.Status == VerificationStatusConstants.Verified
            && !await _context.NursysEnrollment.AnyAsync(x => x.CredentialId == credential.Id))
            _context.NursysEnrollment.Add(new DbEntity.NursysEnrollment { ClinicianId = credential.ClinicianId, CredentialId = credential.Id });

        await _context.SaveChangesAsync();

        await _status.Recompute(credential.Id);

        if (raiseAlert && result.Status is VerificationStatusConstants.Discrepancy or VerificationStatusConstants.Failed)
        {
            var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == credential.ClinicianId);
            await _alerts.Raise(credential.ClinicianId, credential.Id, AlertTypeConstants.Discrepancy,
                $"{clinician.FirstName} {clinician.LastName}: verification of {credential.Type} {credential.Number} came back {result.Status}.",
                $"ver:{verification.Id}");
        }

        return verification;
    }

    private static readonly ManualLicenseVerifier s_manual = new();

    /// <summary>For the automatic check: which verifier would handle this request.</summary>
    internal Task<ILicenseVerifier?> SelectVerifier(LicenseCheckRequest request) => _selector.Select(request);

    internal static string HashRaw(string raw) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
}
