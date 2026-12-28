using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Services;

public interface IInsightService
{
    /// <summary>Every figure on the dashboard for the window ending today, with the window before it for comparison.</summary>
    [QueryMethod("Summary")]
    Task<InsightSummaryModel> Summary(InsightQueryModel query);

    /// <summary>The placements behind "revenue at risk", largest first.</summary>
    [QueryMethod("AtRisk")]
    Task<ListItemsModel<AtRiskPlacementModel>> AtRisk(InsightQueryModel query);

    /// <summary>One metric's daily snapshots for the last N weeks, oldest first. Days without a snapshot are absent, not zero.</summary>
    [QueryMethod("Trend")]
    Task<InsightTrendModel> Trend(InsightTrendQueryModel query);

    /// <summary>
    /// Writes today's snapshot of every metric, overall and per brand, unless today already has one (so the sweep can run as often
    /// as it likes). Acts as the system, not as a caller. Returns the rows written.
    /// </summary>
    Task<int> CaptureSnapshots();
}

/// <summary>
/// The Insights dashboard (Executive and Admin). Reads only: nothing here changes a record. Every figure is worked out from the
/// same rows the working screens show, so a number on the dashboard can always be traced to the list behind it.
/// </summary>
[ScopedLifetime]
public class InsightService : ServiceBase, IInsightService
{
    private static readonly StaffRoleConstants[] Readers = [StaffRoleConstants.Admin, StaffRoleConstants.Executive];

    private static readonly AssignmentStatusConstants[] Open =
        [AssignmentStatusConstants.Pending, AssignmentStatusConstants.Submitted, AssignmentStatusConstants.Confirmed, AssignmentStatusConstants.Active];

    private static readonly CredentialStatusConstants[] Cleared = [CredentialStatusConstants.Verified, CredentialStatusConstants.Expiring];
    private static readonly CredentialStatusConstants[] Waiting = [CredentialStatusConstants.Unverified, CredentialStatusConstants.Flagged];

    public InsightService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<InsightSummaryModel> Summary(InsightQueryModel query)
    {
        query.Validate();
        await GetCallerStaff(Readers);

        var now = _dateService.CurrentDate;
        var (from, toExclusive) = Window(query.Days, now);
        var current = await Compute(query.BrandId, from, toExclusive, now);
        var previous = await Compute(query.BrandId, from.AddDays(-query.Days), from, now);

        var earlier = await EarlierReadings(query.BrandId, from);
        var metrics = Definitions
            .Select(d => new InsightMetricModel
            {
                Key = d.Key,
                Label = d.Label,
                Unit = d.Unit,
                Value = current.GetValueOrDefault(d.Key),
                PreviousValue = InsightKeys.PointInTime.Contains(d.Key) ? earlier.GetValueOrDefault(d.Key) : previous.GetValueOrDefault(d.Key),
                GoodDirection = d.Good,
                LinkPath = d.Link,
            })
            .ToList();

        return new InsightSummaryModel
        {
            Days = query.Days,
            From = from.ToLocalDate(),
            To = toExclusive.AddDays(-1).ToLocalDate(),
            BrandId = query.BrandId,
            Metrics = metrics,
            Sources = await Sources(query.BrandId, from, toExclusive),
            ReadinessByBrand = await ReadinessByBrand(now),
            TimeToClearByWeek = await TimeToClearByWeek(query.BrandId, from, toExclusive),
        };
    }

    public async Task<ListItemsModel<AtRiskPlacementModel>> AtRisk(InsightQueryModel query)
    {
        query.Validate();
        await GetCallerStaff(Readers);

        var now = _dateService.CurrentDate;
        var rows = await AtRiskRows(query.BrandId, now);
        var items = rows
            .Select(r => new AtRiskPlacementModel
            {
                AssignmentId = r.Assignment.Id,
                ClinicianId = r.Assignment.ClinicianId,
                ClinicianName = $"{r.Assignment.Clinician.FirstName} {r.Assignment.Clinician.LastName}".Trim(),
                FacilityName = r.Assignment.Facility.Name,
                StartDate = r.Assignment.StartDate.ToLocalDate(),
                EndDate = r.Assignment.EndDate.ToLocalDate(),
                ReadinessStatus = r.Assignment.ReadinessStatus,
                Reason = Reason(r.Assignment),
                LapsesOn = r.LapsesOn?.ToLocalDate(),
                AmountAtRisk = r.Assignment.BillRateHourly is null || r.Assignment.HoursPerWeek is null ? null : r.Amount,
            })
            .OrderByDescending(x => x.AmountAtRisk ?? -1m)
            .ThenBy(x => x.StartDate)
            .ToList();

        return new ListItemsModel<AtRiskPlacementModel> { Items = items };
    }

    public async Task<InsightTrendModel> Trend(InsightTrendQueryModel query)
    {
        query.Validate();
        await GetCallerStaff(Readers);

        var since = _dateService.CurrentDate.Date.AddDays(-query.Weeks * 7);
        var rows = await _context.MetricSnapshot.AsNoTracking()
            .Where(x => x.MetricKey == query.Key && x.BrandId == query.BrandId && x.SnapshotDate >= since)
            .OrderBy(x => x.SnapshotDate)
            .Select(x => new { x.SnapshotDate, x.Value })
            .ToListAsync();

        return new InsightTrendModel
        {
            Key = query.Key,
            BrandId = query.BrandId,
            Points = rows.Select(x => new InsightPointModel { Date = x.SnapshotDate.ToLocalDate(), Value = x.Value }).ToList(),
        };
    }

    public async Task<int> CaptureSnapshots()
    {
        var now = _dateService.CurrentDate;
        var day = now.Date;
        if (await _context.MetricSnapshot.AnyAsync(x => x.SnapshotDate == day))
            return 0;

        var (from, toExclusive) = Window(SnapshotWindowDays, now);
        var scopes = new List<Guid?> { null };
        scopes.AddRange(await _context.Brand.AsNoTracking().Where(x => x.IsActive).Select(x => (Guid?)x.Id).ToListAsync());

        var written = 0;
        foreach (var brandId in scopes)
        {
            foreach (var (key, value) in await Compute(brandId, from, toExclusive, now))
            {
                if (value is null)
                    continue;

                _context.MetricSnapshot.Add(new DbEntity.MetricSnapshot { SnapshotDate = day, MetricKey = key, BrandId = brandId, Value = value.Value });
                written++;
            }
        }

        await _context.SaveChangesAsync();
        return written;
    }

    /// <summary>Period figures in a snapshot cover this many days ending that day, matching the dashboard's default window.</summary>
    internal const int SnapshotWindowDays = 30;

    /// <summary>The last snapshot taken on or just before the start of the window, for figures that describe "now" and so have no earlier window to recompute.</summary>
    private async Task<Dictionary<string, decimal?>> EarlierReadings(Guid? brandId, DateTime from)
    {
        var rows = await _context.MetricSnapshot.AsNoTracking()
            .Where(x => x.BrandId == brandId && x.SnapshotDate <= from.Date && x.SnapshotDate >= from.Date.AddDays(-7))
            .OrderBy(x => x.SnapshotDate)
            .Select(x => new { x.MetricKey, x.Value })
            .ToListAsync();

        // Oldest first, so the dictionary ends holding the latest reading per key.
        return rows.GroupBy(x => x.MetricKey).ToDictionary(g => g.Key, g => (decimal?)g.Last().Value);
    }

    // ---------------------------------------------------------------------------------------------------- the metrics

    private sealed record Definition(string Key, string Label, string Unit, string Good, string? Link);

    private static readonly Definition[] Definitions =
    [
        new(InsightKeys.ReadinessRate, "Ready to work", "percent", "Up", "/staff/assignments"),
        new(InsightKeys.CliniciansClearedRate, "Clinicians fully cleared", "percent", "Up", "/staff/clinicians"),
        new(InsightKeys.TimeToClearMedian, "Median time to clear", "days", "Down", "/staff/clinicians"),
        new(InsightKeys.TimeToClearP90, "Slowest tenth to clear", "days", "Down", "/staff/clinicians"),
        new(InsightKeys.TimeToReadyMedian, "Median time to ready, per assignment", "days", "Down", "/staff/assignments"),
        new(InsightKeys.RevenueAtRisk, "Revenue at risk", "dollars", "Down", "/staff/assignments?show=notReady"),
        new(InsightKeys.RevenueProtected, "Revenue protected", "dollars", "Up", "/staff/assignments"),
        new(InsightKeys.QueuePending, "Waiting for verification", "count", "Down", "/staff/verification"),
        new(InsightKeys.QueueAgeMedian, "Median wait in the queue", "hours", "Down", "/staff/verification"),
        new(InsightKeys.QueueAgeP90, "Longest waits in the queue", "hours", "Down", "/staff/verification"),
        new(InsightKeys.ThroughputPerCredentialer, "Verifications per credentialer, per week", "perWeek", "Up", "/staff/verification"),
        new(InsightKeys.AutomationRate, "Checked automatically", "percent", "Up", "/staff/verification"),
        new(InsightKeys.PacketsSent, "Packets sent", "count", "None", "/staff/packets"),
        new(InsightKeys.PacketsOpenedRate, "Packets opened", "percent", "Up", "/staff/packets"),
        new(InsightKeys.PacketsTimeToFirstOpen, "Median time to first open", "hours", "Down", "/staff/packets"),
        new(InsightKeys.AlertsOpen, "Open alerts", "count", "Down", "/staff/alerts"),
        new(InsightKeys.AlertsTimeToAck, "Median time to acknowledge an alert", "hours", "Down", "/staff/alerts"),
        new(InsightKeys.MessagesDeliveredRate, "Messages delivered", "percent", "Up", "/staff/messages"),
        new(InsightKeys.ExclusionHitsOpen, "Exclusion hits", "count", "Down", "/staff/alerts?type=ExclusionHit"),
    ];

    private static (DateTime From, DateTime ToExclusive) Window(int days, DateTime now)
    {
        var toExclusive = now.Date.AddDays(1);
        return (toExclusive.AddDays(-days), toExclusive);
    }

    /// <summary>Works out every metric for one window. Point-in-time figures describe now, whatever the window.</summary>
    internal async Task<Dictionary<string, decimal?>> Compute(Guid? brandId, DateTime from, DateTime toExclusive, DateTime now)
    {
        var values = new Dictionary<string, decimal?>();
        var today = now.Date;
        var weeks = Math.Max((toExclusive - from).TotalDays / 7d, 1d / 7d);

        IQueryable<DbEntity.Clinician> clinicians() => _context.Clinician.AsNoTracking()
            .Where(x => x.DeletedAt == null && (brandId == null || x.BrandId == brandId));

        // ---- readiness
        var readiness = await _context.Assignment.AsNoTracking()
            .Where(x => Open.Contains(x.Status) && x.EndDate >= today
                && (x.Status == AssignmentStatusConstants.Active || x.StartDate <= today.AddDays(30))
                && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => x.ReadinessStatus)
            .ToListAsync();
        values[InsightKeys.ReadinessRate] = InsightRules.Rate(readiness.Count(x => x == ReadinessStatusConstants.Ready), readiness.Count);

        // ---- clearing
        var active = await clinicians().Where(x => x.IsActive).Select(x => x.Id).ToListAsync();
        var held = await _context.Credential.AsNoTracking()
            .Where(x => x.DeletedAt == null && x.Clinician.IsActive && x.Clinician.DeletedAt == null && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => new { x.ClinicianId, x.Status })
            .ToListAsync();
        var clearedCount = held.GroupBy(x => x.ClinicianId).Count(g => g.All(c => Cleared.Contains(c.Status)));
        values[InsightKeys.CliniciansClearedRate] = InsightRules.Rate(clearedCount, active.Count);

        var cleared = await clinicians()
            .Where(x => x.FirstClearedTimestamp != null && x.FirstClearedTimestamp >= from && x.FirstClearedTimestamp < toExclusive)
            .Select(x => new { x.CreatedTimestamp, Cleared = x.FirstClearedTimestamp!.Value })
            .ToListAsync();
        var toClear = cleared.Select(x => (x.Cleared - x.CreatedTimestamp).TotalDays).ToList();
        values[InsightKeys.TimeToClearMedian] = InsightRules.Median(toClear);
        values[InsightKeys.TimeToClearP90] = InsightRules.Percentile(toClear, 90);

        var ready = await _context.Assignment.AsNoTracking()
            .Where(x => x.ClearedTimestamp != null && x.ClearedTimestamp >= from && x.ClearedTimestamp < toExclusive && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => new { x.CreatedTimestamp, Cleared = x.ClearedTimestamp!.Value })
            .ToListAsync();
        values[InsightKeys.TimeToReadyMedian] = InsightRules.Median(ready.Select(x => (x.Cleared - x.CreatedTimestamp).TotalDays));

        // ---- revenue
        values[InsightKeys.RevenueAtRisk] = (await AtRiskRows(brandId, now)).Sum(x => x.Amount);
        values[InsightKeys.RevenueProtected] = await RevenueProtected(brandId, from, toExclusive);

        // ---- the verification queue
        var waiting = await _context.Credential.AsNoTracking()
            .Where(x => x.DeletedAt == null && Waiting.Contains(x.Status) && x.Clinician.IsActive && x.Clinician.DeletedAt == null
                && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => x.StatusTimestamp)
            .ToListAsync();
        var ages = waiting.Select(t => Math.Max(0d, (now - t).TotalHours)).ToList();
        values[InsightKeys.QueuePending] = waiting.Count;
        values[InsightKeys.QueueAgeMedian] = InsightRules.Median(ages);
        values[InsightKeys.QueueAgeP90] = InsightRules.Percentile(ages, 90);

        // ---- verifications in the window
        var checks = await _context.Verification.AsNoTracking()
            .Where(x => x.CheckedTimestamp >= from && x.CheckedTimestamp < toExclusive && (brandId == null || x.Credential.Clinician.BrandId == brandId))
            .Select(x => new { x.Source, x.CheckedByUserId })
            .ToListAsync();
        values[InsightKeys.AutomationRate] = InsightRules.Rate(checks.Count(x => InsightRules.IsAutomatic(x.Source)), checks.Count);
        var byPeople = checks.Where(x => x.CheckedByUserId != null).ToList();
        var people = byPeople.Select(x => x.CheckedByUserId).Distinct().Count();
        values[InsightKeys.ThroughputPerCredentialer] = people == 0 ? null : InsightRules.Round((decimal)(byPeople.Count / (double)people / weeks), 1);

        // ---- packets
        var packets = await _context.Packet.AsNoTracking()
            .Where(x => x.CreatedTimestamp >= from && x.CreatedTimestamp < toExclusive && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => new { x.CreatedTimestamp, FirstOpen = x.PacketAccessList.Min(a => (DateTime?)a.AccessedTimestamp) })
            .ToListAsync();
        values[InsightKeys.PacketsSent] = packets.Count;
        values[InsightKeys.PacketsOpenedRate] = InsightRules.Rate(packets.Count(x => x.FirstOpen != null), packets.Count);
        values[InsightKeys.PacketsTimeToFirstOpen] = InsightRules.Median(packets.Where(x => x.FirstOpen != null).Select(x => (x.FirstOpen!.Value - x.CreatedTimestamp).TotalHours));

        // ---- alerts
        values[InsightKeys.AlertsOpen] = await _context.Alert.AsNoTracking()
            .CountAsync(x => x.AcknowledgedTimestamp == null && (brandId == null || x.Clinician.BrandId == brandId));
        var acknowledged = await _context.Alert.AsNoTracking()
            .Where(x => x.AcknowledgedTimestamp != null && x.AcknowledgedTimestamp >= from && x.AcknowledgedTimestamp < toExclusive
                && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => new { x.RaisedTimestamp, Acknowledged = x.AcknowledgedTimestamp!.Value })
            .ToListAsync();
        values[InsightKeys.AlertsTimeToAck] = InsightRules.Median(acknowledged.Select(x => (x.Acknowledged - x.RaisedTimestamp).TotalHours));

        // ---- messages: only those that were attempted, so a text to someone who opted out does not count against delivery
        var statuses = await _context.Message.AsNoTracking()
            .Where(x => x.QueuedTimestamp >= from && x.QueuedTimestamp < toExclusive
                && (x.Status == MessageStatusConstants.Delivered || x.Status == MessageStatusConstants.Sent
                    || x.Status == MessageStatusConstants.Failed || x.Status == MessageStatusConstants.Bounced)
                && (brandId == null || x.Clinician!.BrandId == brandId))
            .Select(x => x.Status)
            .ToListAsync();
        values[InsightKeys.MessagesDeliveredRate] = InsightRules.Rate(statuses.Count(x => x == MessageStatusConstants.Delivered), statuses.Count);

        // ---- exclusion: clinicians whose latest check lists them
        var latest = await _context.ExclusionCheck.AsNoTracking()
            .Where(x => x.Clinician.DeletedAt == null && (brandId == null || x.Clinician.BrandId == brandId))
            .Select(x => new { x.ClinicianId, x.CheckedTimestamp, x.Outcome })
            .ToListAsync();
        values[InsightKeys.ExclusionHitsOpen] = latest
            .GroupBy(x => x.ClinicianId)
            .Count(g => g.OrderByDescending(x => x.CheckedTimestamp).First().Outcome == ExclusionOutcomeConstants.Listed);

        return values;
    }

    private sealed record AtRiskRow(DbEntity.Assignment Assignment, DateTime? LapsesOn, decimal Amount);

    /// <summary>Open assignments that are AtRisk or NotReady and still have days left to run, with the money riding on each.</summary>
    private async Task<List<AtRiskRow>> AtRiskRows(Guid? brandId, DateTime now)
    {
        var today = now.Date;
        var assignments = await _context.Assignment.AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.Facility)
            .Include(x => x.AssignmentGapList)
            .Where(x => Open.Contains(x.Status) && x.EndDate >= today
                && (x.ReadinessStatus == ReadinessStatusConstants.AtRisk || x.ReadinessStatus == ReadinessStatusConstants.NotReady)
                && (brandId == null || x.Clinician.BrandId == brandId))
            .ToListAsync();

        return assignments.Select(a =>
        {
            var gaps = a.AssignmentGapList.Select(g => (g.Kind, g.LapsesOn)).ToArray();
            var from = InsightRules.AtRiskFrom(a.StartDate, gaps);
            var lapses = gaps.All(g => g.Kind == GapKindConstants.ExpiresBeforeEnd) && gaps.Length > 0 ? (DateTime?)from : null;
            return new AtRiskRow(a, lapses, InsightRules.RevenueBetween(a.BillRateHourly, a.HoursPerWeek, from, a.EndDate, today));
        }).ToList();
    }

    private static string? Reason(DbEntity.Assignment assignment)
    {
        var kinds = assignment.AssignmentGapList.Select(g => g.Kind).Distinct().ToList();
        if (kinds.Count == 0)
            return null;

        var parts = kinds.Select(k => k switch
        {
            GapKindConstants.Missing => "something is missing",
            GapKindConstants.Unverified => "something is not verified yet",
            GapKindConstants.ExpiresBeforeEnd => "a credential lapses before the end",
            GapKindConstants.Expired => "a credential has expired",
            GapKindConstants.Flagged => "a credential is flagged",
            _ => "a requirement is not met",
        });
        var text = string.Join("; ", parts);
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    /// <summary>
    /// Assignments that went from AtRisk to Ready in the window, before they ended. The revenue saved is what the assignment is
    /// worth from the day it was fixed (or its start, if later) to its end.
    /// </summary>
    private async Task<decimal> RevenueProtected(Guid? brandId, DateTime from, DateTime toExclusive)
    {
        var events = await _context.AssignmentReadinessEvent.AsNoTracking()
            .Where(x => x.FromReadiness == ReadinessStatusConstants.AtRisk && x.ToReadiness == ReadinessStatusConstants.Ready
                && x.OccurredTimestamp >= from && x.OccurredTimestamp < toExclusive
                && x.Assignment.Status != AssignmentStatusConstants.Cancelled
                && x.Assignment.EndDate >= x.OccurredTimestamp.Date
                && (brandId == null || x.Assignment.Clinician.BrandId == brandId))
            .Select(x => new { x.AssignmentId, x.OccurredTimestamp, x.Assignment.StartDate, x.Assignment.EndDate, x.Assignment.BillRateHourly, x.Assignment.HoursPerWeek })
            .ToListAsync();

        // One assignment counts once, however many times it flipped.
        return events
            .GroupBy(x => x.AssignmentId)
            .Select(g => g.OrderByDescending(x => x.OccurredTimestamp).First())
            .Sum(x => InsightRules.RevenueBetween(x.BillRateHourly, x.HoursPerWeek, x.StartDate, x.EndDate, x.OccurredTimestamp.Date));
    }

    private async Task<List<InsightSourceCountModel>> Sources(Guid? brandId, DateTime from, DateTime toExclusive)
    {
        var rows = await _context.Verification.AsNoTracking()
            .Where(x => x.CheckedTimestamp >= from && x.CheckedTimestamp < toExclusive && (brandId == null || x.Credential.Clinician.BrandId == brandId))
            .GroupBy(x => x.Source)
            .Select(g => new { Source = g.Key, Count = g.Count() })
            .ToListAsync();

        return rows
            .OrderByDescending(x => x.Count)
            .Select(x => new InsightSourceCountModel { Source = EnumNames.Display(x.Source), Count = x.Count })
            .ToList();
    }

    private async Task<List<InsightBrandReadinessModel>> ReadinessByBrand(DateTime now)
    {
        var today = now.Date;
        var rows = await _context.Assignment.AsNoTracking()
            .Where(x => Open.Contains(x.Status) && x.EndDate >= today && (x.Status == AssignmentStatusConstants.Active || x.StartDate <= today.AddDays(30)))
            .Select(x => new { x.Clinician.BrandId, BrandName = x.Clinician.Brand.Name, x.ReadinessStatus })
            .ToListAsync();

        return rows
            .GroupBy(x => new { x.BrandId, x.BrandName })
            .OrderBy(g => g.Key.BrandName)
            .Select(g => new InsightBrandReadinessModel
            {
                BrandId = g.Key.BrandId,
                BrandName = g.Key.BrandName,
                Ready = g.Count(x => x.ReadinessStatus == ReadinessStatusConstants.Ready),
                Total = g.Count(),
            })
            .ToList();
    }

    private async Task<List<InsightWeekModel>> TimeToClearByWeek(Guid? brandId, DateTime from, DateTime toExclusive)
    {
        var cleared = await _context.Clinician.AsNoTracking()
            .Where(x => x.DeletedAt == null && x.FirstClearedTimestamp != null && x.FirstClearedTimestamp >= from && x.FirstClearedTimestamp < toExclusive
                && (brandId == null || x.BrandId == brandId))
            .Select(x => new { x.CreatedTimestamp, Cleared = x.FirstClearedTimestamp!.Value })
            .ToListAsync();

        var weeks = new List<InsightWeekModel>();
        for (var start = from; start < toExclusive; start = start.AddDays(7))
        {
            var end = start.AddDays(7);
            var inWeek = cleared.Where(x => x.Cleared >= start && x.Cleared < end).Select(x => (x.Cleared - x.CreatedTimestamp).TotalDays).ToList();
            weeks.Add(new InsightWeekModel { WeekStart = start.ToLocalDate(), MedianDays = InsightRules.Median(inWeek), Count = inWeek.Count });
        }

        return weeks;
    }
}
