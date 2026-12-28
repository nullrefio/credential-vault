using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Services;

public interface IReferenceService
{
    [QueryMethod("ForClinician")]
    Task<ListItemsModel<ReferenceRequestModel>> GetForClinician(Guid clinicianId);

    /// <summary>Mints a private link, stores only its hash, and emails it to the referee.</summary>
    [CommandMethod]
    Task<ReferenceRequestModel> Request(CreateReferenceRequestModel model);

    /// <summary>Staff confirm a received reference is real and acceptable. Received to Verified only.</summary>
    [CommandMethod]
    Task<ReferenceRequestModel> MarkVerified(Guid referenceRequestId);

    /// <summary>Anonymous: what the referee sees at their link. One failure for every bad token.</summary>
    [QueryMethod("Form")]
    Task<ReferenceFormModel> GetForm(string token);

    /// <summary>Anonymous: the referee's answers (or a decline). A link works once.</summary>
    [CommandMethod]
    Task Submit(SubmitReferenceModel model);
}

/// <summary>
/// References by emailed private link (D5-style token: 256 bits, hash stored). The referee needs no account; the token is the
/// whole credential, so every miss (unknown, lapsed, already answered) is the same <see cref="UnauthorizedException"/>, and
/// the form shows the clinician's name and profession only.
/// </summary>
[ScopedLifetime]
public class ReferenceService : ServiceBase, IReferenceService
{
    /// <summary>How long a referee has to answer.</summary>
    public static readonly TimeSpan LinkLifetime = TimeSpan.FromDays(14);

    /// <summary>A clinician may have this many outstanding requests; more is spam to strangers.</summary>
    public const int MaxOutstandingPerClinician = 10;

    private readonly INotificationService _notifications;

    public ReferenceService(IServiceConfiguration serviceConfiguration, INotificationService notifications)
        : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<ReferenceRequestModel>> GetForClinician(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);
        var now = _dateService.CurrentDate;

        var items = await _context.ReferenceRequest
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.RequestedTimestamp)
            .ToListAsync();

        return items.Select(x => x.ToModel(now)).ToListModel(new SearchCriteriaModel());
    }

    public async Task<ReferenceRequestModel> Request(CreateReferenceRequestModel model)
    {
        model.Validate();
        await EnsureStaffOrSelf(model.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        var clinician = await _context.Clinician
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        if (model.CredentialId is { } credentialId)
        {
            var belongs = await _context.Credential.AnyAsync(x => x.Id == credentialId && x.ClinicianId == model.ClinicianId && x.DeletedAt == null);
            if (!belongs) throw ValidationFailure.For(nameof(model.CredentialId), "That credential is not on this clinician's record.");
        }

        var now = _dateService.CurrentDate;
        var outstanding = await _context.ReferenceRequest
            .CountAsync(x => x.ClinicianId == model.ClinicianId && x.Status == ReferenceStatusConstants.Requested && x.ExpiresTimestamp > now);
        if (outstanding >= MaxOutstandingPerClinician)
            throw ValidationFailure.For(nameof(model.RefereeEmail), "Too many reference requests are waiting for an answer.");

        var rawToken = SecureToken.Generate();
        var entity = new DbEntity.ReferenceRequest
        {
            ClinicianId = model.ClinicianId,
            CredentialId = model.CredentialId,
            RefereeName = model.RefereeName.Trim(),
            RefereeEmail = model.RefereeEmail.Trim().ToLowerInvariant(),
            TokenHash = SecureToken.Hash(rawToken),
            Status = ReferenceStatusConstants.Requested,
            RequestedTimestamp = now,
            ExpiresTimestamp = now.Add(LinkLifetime),
        };
        _context.ReferenceRequest.Add(entity);
        await _context.SaveChangesAsync();

        // The request exists either way; a failed send is logged and staff can ask again.
        try
        {
            await _notifications.SendReferenceRequest(entity.Id, entity.RefereeEmail, entity.RefereeName,
                $"{clinician.FirstName} {clinician.LastName}".Trim(), rawToken, entity.ExpiresTimestamp);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reference request {ReferenceRequestId} was saved but the message failed", entity.Id);
        }

        return entity.ToModel(now);
    }

    public async Task<ReferenceRequestModel> MarkVerified(Guid referenceRequestId)
    {
        var caller = await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        var entity = await _context.ReferenceRequest
            .FirstOrDefaultAsync(x => x.Id == referenceRequestId)
            .ThrowIfNotFoundAsync(nameof(_context.ReferenceRequest));

        if (entity.Status != ReferenceStatusConstants.Received)
            throw ValidationFailure.For(nameof(referenceRequestId), "Only a reference that has been received can be marked verified.");

        entity.Status = ReferenceStatusConstants.Verified;
        entity.VerifiedByUserId = caller.Id;
        await _context.SaveChangesAsync();

        return entity.ToModel(_dateService.CurrentDate);
    }

    public async Task<ReferenceFormModel> GetForm(string token)
    {
        var entity = await FindOpen(token);
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == entity.ClinicianId);

        return new ReferenceFormModel
        {
            RefereeName = entity.RefereeName,
            ClinicianName = $"{clinician.FirstName} {clinician.LastName}".Trim(),
            Profession = clinician.Profession,
            ExpiresTimestamp = entity.ExpiresTimestamp.ToLocalDateTime(),
        };
    }

    public async Task Submit(SubmitReferenceModel model)
    {
        model.Validate();
        var entity = await FindOpen(model.Token, track: true);
        var now = _dateService.CurrentDate;

        if (model.Declined)
        {
            entity.Status = ReferenceStatusConstants.Declined;
        }
        else
        {
            // Free text from a stranger: sanitised on the way in, so nothing downstream has to remember to.
            entity.Responses = new DbEntity.ReferenceResponses
            {
                Relationship = model.Relationship?.HtmlSanitize(),
                HowLong = model.HowLong?.HtmlSanitize(),
                Rating = model.Rating,
                WouldRecommend = model.WouldRecommend,
                Comments = model.Comments?.HtmlSanitize(),
            };
            entity.Status = ReferenceStatusConstants.Received;
        }

        entity.RespondedTimestamp = now;
        await _context.SaveChangesAsync();
    }

    /// <summary>The request for a token that is known, unanswered and unexpired. Anything else is one 401.</summary>
    private async Task<DbEntity.ReferenceRequest> FindOpen(string token, bool track = false)
    {
        if (string.IsNullOrWhiteSpace(token)) throw new UnauthorizedException();

        var hash = SecureToken.Hash(token.Trim());
        var query = track ? _context.ReferenceRequest : _context.ReferenceRequest.AsNoTracking();
        var entity = await query.FirstOrDefaultAsync(x => x.TokenHash == hash);

        if (entity is null || entity.Status != ReferenceStatusConstants.Requested || entity.ExpiresTimestamp <= _dateService.CurrentDate)
            throw new UnauthorizedException();

        return entity;
    }
}
