using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;

public interface ICredentialStatusService
{
    /// <summary>
    /// Recomputes and saves one credential's status from its latest verification and expiry. The <b>only</b> place
    /// <c>credential.status</c> changes, so it can never disagree with its history. Returns the new status.
    /// </summary>
    Task<CredentialStatusConstants> Recompute(Guid credentialId);
}

[ScopedLifetime]
public class CredentialStatusService : ServiceBase, ICredentialStatusService
{
    private readonly IAssignmentReadinessService _readiness;

    public CredentialStatusService(IServiceConfiguration serviceConfiguration, IAssignmentReadinessService readiness) : base(serviceConfiguration)
    {
        _readiness = readiness.ThrowIfArgumentNull();
    }

    public async Task<CredentialStatusConstants> Recompute(Guid credentialId)
    {
        var credential = await _context.Credential
            .FirstOrDefaultAsync(x => x.Id == credentialId)
            .ThrowIfNotFoundAsync(nameof(_context.Credential));

        var latest = await _context.Verification
            .AsNoTracking()
            .Where(x => x.CredentialId == credentialId)
            .OrderByDescending(x => x.CheckedTimestamp)
            .ThenByDescending(x => x.CreatedTimestamp)
            .Select(x => new { x.Status, x.Source })
            .FirstOrDefaultAsync();

        var now = _dateService.CurrentDate;
        var needsReview = HealthRules.IsHealthType(credential.Type)
            && HealthRules.NeedsReview(credential.Type, credential.Result, await HasClearance(credential));
        var status = CredentialStatusRules.Compute(latest?.Status, latest?.Source, credential.ExpiryDate, now, needsReview);

        if (credential.Status != status)
        {
            credential.Status = status;
            credential.StatusTimestamp = now;
            await _context.SaveChangesAsync();
        }

        await MarkFirstCleared(credential.ClinicianId, now);

        // Readiness depends on dates and details as well as on status, so it is worked out whether or not the status moved.
        await _readiness.RecomputeForClinician(credential.ClinicianId);

        return status;
    }

    /// <summary>A positive TB test is cleared by a later (or same-day) TB record whose result is Clear, such as a chest X-ray read.</summary>
    private async Task<bool> HasClearance(DbEntity.Credential credential)
    {
        if (credential.Type != CredentialTypeConstants.TbTest || credential.Result != HealthResultConstants.Positive)
            return false;

        return await _context.Credential.AsNoTracking().AnyAsync(x =>
            x.ClinicianId == credential.ClinicianId && x.DeletedAt == null && x.Id != credential.Id
            && x.Type == CredentialTypeConstants.TbTest && x.Result == HealthResultConstants.Clear
            && (credential.ResultDate == null || x.ResultDate >= credential.ResultDate));
    }

    /// <summary>
    /// Stamps the clinician once, the first time everything they hold is Verified and current. Never cleared again, so "time to
    /// clear" measures the first clearance and not the latest renewal.
    /// </summary>
    private async Task MarkFirstCleared(Guid clinicianId, DateTime now)
    {
        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == clinicianId);
        if (clinician is null || clinician.FirstClearedTimestamp is not null)
            return;

        var statuses = await _context.Credential
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.DeletedAt == null)
            .Select(x => x.Status)
            .ToListAsync();

        if (statuses.Count > 0 && statuses.All(x => x is CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring))
        {
            clinician.FirstClearedTimestamp = now;
            await _context.SaveChangesAsync();
        }
    }
}
