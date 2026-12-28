using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;

public interface IAssignmentReadinessService
{
    /// <summary>
    /// Works out one assignment's gaps and readiness from its requirement set and the clinician's credentials, saves them, writes a
    /// readiness event when the readiness changed and raises the assignment alerts. The <b>only</b> place
    /// <c>assignment.readiness_status</c> changes. A cancelled or completed assignment has no gaps and is left as it was.
    /// </summary>
    Task<ReadinessStatusConstants> Recompute(Guid assignmentId);

    /// <summary>Every open assignment of one clinician: call after anything that changes their credentials.</summary>
    Task RecomputeForClinician(Guid clinicianId);

    /// <summary>Every open assignment that uses a requirement set: call after the set is edited.</summary>
    Task RecomputeForRequirementSet(Guid requirementSetId);

    /// <summary>Every open assignment; the daily sweep, because time passing changes readiness. Returns how many were checked.</summary>
    Task<int> RecomputeAll();
}

[ScopedLifetime]
public class AssignmentReadinessService : ServiceBase, IAssignmentReadinessService
{
    /// <summary>Days before the start at which a not-ready assignment raises an alert, loosest first.</summary>
    internal static readonly int[] NotReadyAlertDays = [14, 3];

    internal static readonly AssignmentStatusConstants[] Open =
    [
        AssignmentStatusConstants.Pending,
        AssignmentStatusConstants.Submitted,
        AssignmentStatusConstants.Confirmed,
        AssignmentStatusConstants.Active,
    ];

    private readonly AlertService _alerts;

    public AssignmentReadinessService(IServiceConfiguration serviceConfiguration, AlertService alerts) : base(serviceConfiguration)
    {
        _alerts = alerts.ThrowIfArgumentNull();
    }

    public async Task<ReadinessStatusConstants> Recompute(Guid assignmentId)
    {
        var assignment = await _context.Assignment
            .Include(x => x.AssignmentGapList)
            .Include(x => x.Clinician)
            .Include(x => x.Facility)
            .FirstOrDefaultAsync(x => x.Id == assignmentId)
            .ThrowIfNotFoundAsync(nameof(_context.Assignment));

        if (!Open.Contains(assignment.Status))
        {
            if (assignment.AssignmentGapList.Count > 0)
            {
                _context.AssignmentGap.RemoveRange(assignment.AssignmentGapList);
                await _context.SaveChangesAsync();
            }

            return assignment.ReadinessStatus;
        }

        var now = _dateService.CurrentDate;

        var items = await _context.RequirementItem
            .AsNoTracking()
            .Where(x => x.RequirementSetId == assignment.RequirementSetId)
            .OrderBy(x => x.SortOrder)
            .ToListAsync();

        var credentials = await _context.Credential
            .AsNoTracking()
            .Where(x => x.ClinicianId == assignment.ClinicianId && x.DeletedAt == null)
            .Select(x => new CredentialFacts(x.Id, x.Type, x.SubType, x.IssuingState, x.Status, x.ExpiryDate, x.Number, x.IsMultistate, x.Result == HealthResultConstants.DeclinedWithExemption))
            .ToListAsync();

        var results = AssignmentRules.Evaluate(
            items.Select(x => new ItemFacts(x.Id, x.CredentialType, x.SubType, x.MustBeVerified, x.MustBeValidThroughAssignmentEnd, x.AcceptsCompactLicense, x.IsOptional, x.AcceptsDeclination)),
            credentials,
            assignment.Facility.State,
            assignment.EndDate,
            CompactRules.Matcher(await CompactRules.ImplementedStates(_context.CompactJurisdiction), assignment.Facility.State));

        var readiness = AssignmentRules.Readiness(results, assignment.StartDate, now);
        var gaps = results.Where(x => x.Gap is not null && !x.Item.IsOptional).ToList();

        SyncGaps(assignment, gaps);

        if (assignment.ReadinessStatus != readiness)
        {
            _context.AssignmentReadinessEvent.Add(new DbEntity.AssignmentReadinessEvent
            {
                AssignmentId = assignment.Id,
                FromReadiness = assignment.ReadinessStatus,
                ToReadiness = readiness,
                GapSummary = Truncate(Summary(gaps), DbEntity.AssignmentReadinessEvent.MaxLengthValues.GapSummary),
                OccurredTimestamp = now,
            });
            assignment.ReadinessStatus = readiness;
            assignment.ReadinessTimestamp = now;
            if (readiness == ReadinessStatusConstants.Ready && assignment.ClearedTimestamp is null)
                assignment.ClearedTimestamp = now;
        }

        await _context.SaveChangesAsync();
        await RaiseAlerts(assignment, gaps, now);

        return readiness;
    }

    public async Task RecomputeForClinician(Guid clinicianId)
    {
        var ids = await _context.Assignment
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && Open.Contains(x.Status))
            .Select(x => x.Id)
            .ToListAsync();

        foreach (var id in ids) await RecomputeSafely(id);
    }

    public async Task RecomputeForRequirementSet(Guid requirementSetId)
    {
        var ids = await _context.Assignment
            .AsNoTracking()
            .Where(x => x.RequirementSetId == requirementSetId && Open.Contains(x.Status))
            .Select(x => x.Id)
            .ToListAsync();

        foreach (var id in ids) await RecomputeSafely(id);
    }

    public async Task<int> RecomputeAll()
    {
        var ids = await _context.Assignment
            .AsNoTracking()
            .Where(x => Open.Contains(x.Status))
            .Select(x => x.Id)
            .ToListAsync();

        foreach (var id in ids) await RecomputeSafely(id);
        return ids.Count;
    }

    // One assignment that cannot be worked out must not stop the credential save or the sweep that asked.
    private async Task RecomputeSafely(Guid assignmentId)
    {
        try
        {
            await Recompute(assignmentId);
        }
        catch (Exception ex)
        {
            _context.ChangeTracker.Clear();
            _logger.LogWarning(ex, "Readiness of assignment {AssignmentId} could not be worked out", assignmentId);
        }
    }

    /// <summary>Rewrites the gap rows only when they differ, so the daily sweep does not churn the table.</summary>
    private void SyncGaps(DbEntity.Assignment assignment, List<ItemResult> gaps)
    {
        static string Key(Guid item, GapKindConstants kind, Guid? credential, DateTime? lapses) => $"{item}|{kind}|{credential}|{lapses:yyyyMMdd}";

        var wanted = gaps.Select(x => Key(x.Item.Id, x.Gap!.Value, x.Match?.Id, x.LapsesOn)).ToHashSet();
        var have = assignment.AssignmentGapList.Select(x => Key(x.RequirementItemId, x.Kind, x.CredentialId, x.LapsesOn)).ToHashSet();
        if (wanted.SetEquals(have) && assignment.AssignmentGapList.Count == gaps.Count) return;

        _context.AssignmentGap.RemoveRange(assignment.AssignmentGapList);
        foreach (var gap in gaps)
        {
            _context.AssignmentGap.Add(new DbEntity.AssignmentGap
            {
                AssignmentId = assignment.Id,
                RequirementItemId = gap.Item.Id,
                Kind = gap.Gap!.Value,
                CredentialId = gap.Match?.Id,
                LapsesOn = gap.LapsesOn,
            });
        }
    }

    private async Task RaiseAlerts(DbEntity.Assignment assignment, List<ItemResult> gaps, DateTime now)
    {
        var who = $"{assignment.Clinician.FirstName} {assignment.Clinician.LastName}";
        var where = assignment.Facility.Name;

        try
        {
            foreach (var gap in gaps.Where(x => x.Gap == GapKindConstants.ExpiresBeforeEnd && x.Match is not null))
            {
                var name = AssignmentRules.NameOf(gap.Item.Type, gap.Item.SubType);
                await _alerts.Raise(
                    assignment.ClinicianId,
                    gap.Match!.Id,
                    AlertTypeConstants.ExpiresBeforeAssignmentEnd,
                    $"{who}'s {name} expires {gap.LapsesOn:MMM d, yyyy}, before the {where} assignment ends {assignment.EndDate:MMM d, yyyy}.",
                    $"asg-exp:{assignment.Id}:{gap.Match.Id}");
            }

            // Not-ready for the start itself: anything but a credential that lapses later.
            var blocking = gaps.Where(x => x.Gap != GapKindConstants.ExpiresBeforeEnd).ToList();
            var daysToStart = (assignment.StartDate.Date - now.Date).Days;
            if (blocking.Count > 0 && daysToStart is >= 0 and <= 14)
            {
                foreach (var days in NotReadyAlertDays.Where(d => daysToStart <= d))
                {
                    var list = string.Join("; ", blocking.Take(3).Select(x => AssignmentRules.Describe(x.Gap!.Value, AssignmentRules.NameOf(x.Item.Type, x.Item.SubType), x.LapsesOn)));
                    var more = blocking.Count > 3 ? $" and {blocking.Count - 3} more" : string.Empty;
                    await _alerts.Raise(
                        assignment.ClinicianId,
                        null,
                        AlertTypeConstants.AssignmentNotReady,
                        $"{who} starts at {where} on {assignment.StartDate:MMM d, yyyy} and is not ready: {list}{more}.",
                        $"asg-nr:{assignment.Id}:{days}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Assignment alerts for {AssignmentId} could not be raised", assignment.Id);
        }
    }

    private static string Summary(List<ItemResult> gaps)
        => gaps.Count == 0
            ? "No gaps."
            : string.Join("; ", gaps.Select(x => AssignmentRules.Describe(x.Gap!.Value, AssignmentRules.NameOf(x.Item.Type, x.Item.SubType), x.LapsesOn)));

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
