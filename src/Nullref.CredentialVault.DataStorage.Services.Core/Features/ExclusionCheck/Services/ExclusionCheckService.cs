using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.Integrations.NpiData.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services;

public interface IExclusionCheckService
{
    /// <summary>The most recent result per list for one clinician.</summary>
    [QueryMethod("Latest")]
    Task<ListItemsModel<ExclusionCheckModel>> GetLatest(Guid clinicianId);

    /// <summary>Runs the checks now (on demand). Staff only.</summary>
    [CommandMethod]
    Task<ExclusionRunResultModel> Run(Guid clinicianId);

    [CommandMethod]
    Task<ExclusionCheckModel> RecordManual(RecordManualExclusionModel model);
}

/// <summary>
/// Exclusion standing, through NpiData only (D4): OIG LEIE, SAM.gov and the state Medicaid lists it has loaded. No local copy
/// of any list. NpiData matches by NPI; a clinician with no NPI (or one NPPES does not know) gets
/// <see cref="ExclusionOutcomeConstants.ManualReviewNeeded"/> and a person records the result. Nothing ever auto-confirms a
/// name-only match.
/// </summary>
/// <remarks>
/// Rows are append-only. The clinician's single <c>ExclusionStatus</c> credential mirrors the result as a verification
/// (Listed = Discrepancy, Clear = Verified, manual review = Pending), so exclusion standing flows through the same status rule
/// as everything else.
/// </remarks>
[ScopedLifetime]
public class ExclusionCheckService : ServiceBase, IExclusionCheckService
{
    /// <summary>The list name used when NpiData reports no listing at all.</summary>
    public const string AllListsName = "OIG LEIE, SAM.gov and loaded state Medicaid lists (via NpiData)";

    private readonly INpiDataGateway _npiData;
    private readonly ICredentialStatusService _status;
    private readonly AlertService _alerts;

    public ExclusionCheckService(IServiceConfiguration serviceConfiguration, INpiDataGateway npiData, ICredentialStatusService status, AlertService alerts)
        : base(serviceConfiguration)
    {
        _alerts = alerts.ThrowIfArgumentNull();
        _npiData = npiData.ThrowIfArgumentNull();
        _status = status.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<ExclusionCheckModel>> GetLatest(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);

        var rows = await _context.ExclusionCheck
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.CheckedTimestamp)
            .ToListAsync();

        return rows
            .GroupBy(x => x.ListName)
            .Select(g => g.First())
            .OrderBy(x => x.ListName)
            .Select(x => x.ToModel())
            .ToListModel(new SearchCriteriaModel());
    }

    public async Task<ExclusionRunResultModel> Run(Guid clinicianId)
    {
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);
        return await RunFor(clinicianId, checkedByUserId: _userContextService.UserId);
    }

    /// <summary>
    /// The check itself, with no caller check, for the places that already hold authority: clinician creation and the
    /// monitoring job. Never throws on an NpiData failure; <see cref="ExclusionRunResultModel.Unavailable"/> says so.
    /// </summary>
    public async Task<ExclusionRunResultModel> RunFor(Guid clinicianId, Guid? checkedByUserId)
    {
        var clinician = await _context.Clinician
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == clinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var now = _dateService.CurrentDate;
        var rows = new List<DbEntity.ExclusionCheck>();

        NpiProviderRecord? record = null;
        if (!string.IsNullOrWhiteSpace(clinician.Npi))
        {
            var result = await _npiData.GetRecord(clinician.Npi);
            if (!result.Succeeded)
                return new ExclusionRunResultModel { ClinicianId = clinicianId, Unavailable = true };
            record = result.Value is { Found: true } ? result.Value : null;
        }

        if (record is null)
        {
            rows.Add(Row(clinicianId, "Manual review", ExclusionOutcomeConstants.ManualReviewNeeded, now, checkedByUserId: null,
                clinician.Npi is null
                    ? "No NPI on file; NpiData matches by NPI only. A person must check the lists and record evidence."
                    : "NPI not found in NPPES via NpiData. A person must check the lists and record evidence."));
        }
        else if (record.Exclusions.Count == 0)
        {
            rows.Add(Row(clinicianId, AllListsName, ExclusionOutcomeConstants.Clear, now, checkedByUserId: null, "No listing found for this NPI."));
        }
        else
        {
            foreach (var entry in record.Exclusions)
                rows.Add(Row(clinicianId, entry.ListName,
                    entry.IsCurrent ? ExclusionOutcomeConstants.Listed : ExclusionOutcomeConstants.Clear, now, checkedByUserId: null,
                    entry.IsCurrent ? entry.Detail : "Previously listed; NpiData shows the listing is no longer current."));
        }

        _context.ExclusionCheck.AddRange(rows);
        await _context.SaveChangesAsync();

        await MirrorOntoCredential(clinicianId, rows, now);
        await RaiseIfListed(clinician, rows, now);

        return new ExclusionRunResultModel
        {
            ClinicianId = clinicianId,
            AnyListed = rows.Any(x => x.Outcome == ExclusionOutcomeConstants.Listed),
            NeedsManualReview = rows.Any(x => x.Outcome == ExclusionOutcomeConstants.ManualReviewNeeded),
            Checks = rows.Select(x => x.ToModel()).ToList(),
        };
    }

    public async Task<ExclusionCheckModel> RecordManual(RecordManualExclusionModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        await _context.Clinician
            .AnyAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var belongs = await _context.CredentialDocument
            .AnyAsync(x => x.Id == model.EvidenceDocumentId && x.ClinicianId == model.ClinicianId);
        if (!belongs) throw ValidationFailure.For(nameof(model.EvidenceDocumentId), "That file is not on this clinician's record.");

        var now = _dateService.CurrentDate;
        var row = Row(model.ClinicianId, model.ListName.Trim(), model.Outcome, now, caller.Id, model.Detail);
        row.Source = VerificationSourceConstants.Manual;
        row.EvidenceDocumentId = model.EvidenceDocumentId;

        _context.ExclusionCheck.Add(row);
        await _context.SaveChangesAsync();
        await MirrorOntoCredential(model.ClinicianId, [row], now);
        await RaiseIfListed(await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == model.ClinicianId), [row], now);

        return row.ToModel();
    }

    private DbEntity.ExclusionCheck Row(Guid clinicianId, string listName, ExclusionOutcomeConstants outcome, DateTime now, Guid? checkedByUserId, string? detail)
        => new()
        {
            ClinicianId = clinicianId,
            ListName = Truncate(listName, DbEntity.ExclusionCheck.MaxLengthValues.ListName),
            Source = VerificationSourceConstants.NpiDataExclusion,
            Outcome = outcome,
            CheckedTimestamp = now,
            CheckedByUserId = checkedByUserId,
            Detail = detail is null ? null : Truncate(detail, DbEntity.ExclusionCheck.MaxLengthValues.Detail),
        };

    /// <summary>One <c>ExclusionStatus</c> credential per clinician carries the roll-up through the normal status rule.</summary>
    private async Task MirrorOntoCredential(Guid clinicianId, IReadOnlyCollection<DbEntity.ExclusionCheck> rows, DateTime now)
    {
        var credential = await _context.Credential
            .FirstOrDefaultAsync(x => x.ClinicianId == clinicianId && x.Type == CredentialTypeConstants.ExclusionStatus && x.DeletedAt == null);

        if (credential is null)
        {
            credential = new DbEntity.Credential
            {
                ClinicianId = clinicianId,
                Type = CredentialTypeConstants.ExclusionStatus,
                IssuingBody = "Federal and state exclusion lists",
                Status = CredentialStatusConstants.Unverified,
                StatusTimestamp = now,
            };
            _context.Credential.Add(credential);
        }

        var status = rows.Any(x => x.Outcome == ExclusionOutcomeConstants.Listed) ? VerificationStatusConstants.Discrepancy
            : rows.Any(x => x.Outcome == ExclusionOutcomeConstants.ManualReviewNeeded) ? VerificationStatusConstants.Pending
            : VerificationStatusConstants.Verified;
        var manual = rows.All(x => x.Source == VerificationSourceConstants.Manual);

        _context.Verification.Add(new DbEntity.Verification
        {
            CredentialId = credential.Id,
            Source = manual ? VerificationSourceConstants.Manual : VerificationSourceConstants.NpiDataExclusion,
            Status = status,
            CheckedTimestamp = now,
            CheckedByUserId = rows.Select(x => x.CheckedByUserId).FirstOrDefault(x => x is not null),
            EvidenceDocumentId = rows.Select(x => x.EvidenceDocumentId).FirstOrDefault(x => x is not null),
            Notes = string.Join("; ", rows.Select(x => $"{x.ListName}: {x.Outcome}")),
        });
        await _context.SaveChangesAsync();

        await _status.Recompute(credential.Id);
    }

    /// <summary>One alert per clinician per list per day, however often the check runs.</summary>
    private async Task RaiseIfListed(DbEntity.Clinician clinician, IEnumerable<DbEntity.ExclusionCheck> rows, DateTime now)
    {
        foreach (var row in rows.Where(x => x.Outcome == ExclusionOutcomeConstants.Listed))
            await _alerts.Raise(clinician.Id, null, AlertTypeConstants.ExclusionHit,
                $"{clinician.FirstName} {clinician.LastName} is listed on {row.ListName}.",
                $"excl:{clinician.Id}:{row.ListName}:{now:yyyyMMdd}");
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
