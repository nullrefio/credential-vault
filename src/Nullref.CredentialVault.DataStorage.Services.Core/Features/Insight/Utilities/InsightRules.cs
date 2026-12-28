namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Utilities;

/// <summary>
/// The arithmetic behind the Insights dashboard, kept pure so every figure can be checked by a test: medians and percentiles,
/// what counts as an automatic verification, and the revenue formula. The service gathers rows; this decides what they mean.
/// </summary>
public static class InsightRules
{
    /// <summary>Nearest-rank percentile (0 to 100) of the values, or null when there are none.</summary>
    public static decimal? Percentile(IEnumerable<double> values, double percent)
    {
        var sorted = values.Order().ToArray();
        if (sorted.Length == 0)
            return null;

        var rank = (int)Math.Ceiling(percent / 100d * sorted.Length);
        return Round((decimal)sorted[Math.Clamp(rank, 1, sorted.Length) - 1], 1);
    }

    /// <summary>Median, with the mean of the two middle values for an even count.</summary>
    public static decimal? Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        if (sorted.Length == 0)
            return null;

        var middle = sorted.Length / 2;
        var value = sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2d;
        return Round((decimal)value, 1);
    }

    /// <summary>A share as a percentage with one decimal, or null when there is nothing to divide by.</summary>
    public static decimal? Rate(int part, int whole) => whole == 0 ? null : Round(part * 100m / whole, 1);

    public static decimal Round(decimal value, int places) => Math.Round(value, places, MidpointRounding.AwayFromZero);

    /// <summary>True when a person did not do the check: a data service, a vendor or the exclusion lists did.</summary>
    public static bool IsAutomatic(VerificationSourceConstants source)
        => source is not (VerificationSourceConstants.Unknown or VerificationSourceConstants.Manual);

    /// <summary>
    /// Billable revenue from <paramref name="from"/> to the end of an assignment: rate times hours a week, per day. Nothing is
    /// counted for days already gone, and an assignment with no rate or hours is worth nothing here.
    /// </summary>
    public static decimal RevenueBetween(decimal? billRateHourly, decimal? hoursPerWeek, DateTime from, DateTime end, DateTime today)
    {
        if (billRateHourly is null || hoursPerWeek is null)
            return 0m;

        var start = from.Date > today.Date ? from.Date : today.Date;
        var days = (end.Date - start).Days;
        return days <= 0 ? 0m : Round(billRateHourly.Value * hoursPerWeek.Value / 7m * days, 0);
    }

    /// <summary>
    /// Where the money starts to be at risk: the earliest date a credential lapses when that is the only trouble, otherwise the
    /// start of the assignment (a missing or unverified item blocks the first shift).
    /// </summary>
    public static DateTime AtRiskFrom(DateTime start, IReadOnlyCollection<(GapKindConstants Kind, DateTime? LapsesOn)> gaps)
    {
        if (gaps.Count == 0 || gaps.Any(g => g.Kind != GapKindConstants.ExpiresBeforeEnd))
            return start;

        var lapses = gaps.Where(g => g.LapsesOn is not null).Select(g => g.LapsesOn!.Value).ToArray();
        return lapses.Length == 0 ? start : lapses.Min();
    }
}
