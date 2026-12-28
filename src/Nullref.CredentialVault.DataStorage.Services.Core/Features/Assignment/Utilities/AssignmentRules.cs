namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;

/// <summary>What the rules need to know about a credential.</summary>
public sealed record CredentialFacts(Guid Id, CredentialTypeConstants Type, string? SubType, string? State, CredentialStatusConstants Status, DateTime? ExpiryDate, string? Number = null, bool IsMultistate = false, bool Declined = false);

/// <summary>What the rules need to know about one line of a requirement set.</summary>
public sealed record ItemFacts(
    Guid Id,
    CredentialTypeConstants Type,
    string? SubType,
    bool MustBeVerified,
    bool MustBeValidThroughAssignmentEnd,
    bool AcceptsCompactLicense,
    bool IsOptional,
    bool AcceptsDeclination = false);

/// <summary>How one requirement line stands. <see cref="Gap"/> is null when it is met.</summary>
public sealed record ItemResult(ItemFacts Item, CredentialFacts? Match, GapKindConstants? Gap, DateTime? LapsesOn);

/// <summary>
/// The rules that turn a requirement set and a clinician's credentials into gaps and a readiness. Pure, so a test can pin every
/// branch without a database. <see cref="AssignmentReadinessService"/> applies them and is the only place readiness changes.
/// </summary>
public static class AssignmentRules
{
    /// <summary>Within this many days of the start, unverified items make an assignment at risk rather than not ready.</summary>
    public const int AtRiskWindowDays = 14;

    /// <summary>
    /// Lines in order, each with the best matching credential and what is wrong with it. <paramref name="compactMatch"/> says
    /// whether a credential that is not from the facility's state still meets a state-license line that accepts a compact
    /// license (it is supplied once compact data exists; until then only the facility's own state matches).
    /// </summary>
    public static IReadOnlyList<ItemResult> Evaluate(
        IEnumerable<ItemFacts> items,
        IReadOnlyCollection<CredentialFacts> credentials,
        string? facilityState,
        DateTime endDate,
        Func<CredentialFacts, bool>? compactMatch = null)
    {
        var results = new List<ItemResult>();
        foreach (var item in items)
        {
            var match = credentials
                .Where(c => Matches(item, c, facilityState, compactMatch))
                .OrderBy(c => c.Declined ? 1 : 0)
                .ThenBy(c => Rank(c.Status))
                .ThenByDescending(c => c.ExpiryDate ?? DateTime.MaxValue)
                .FirstOrDefault();

            results.Add(Classify(item, match, endDate));
        }

        return results;
    }

    internal static bool Matches(ItemFacts item, CredentialFacts credential, string? facilityState, Func<CredentialFacts, bool>? compactMatch)
    {
        if (credential.Type != item.Type) return false;

        if (!string.IsNullOrWhiteSpace(item.SubType)
            && !string.Equals(credential.SubType?.Trim(), item.SubType.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;

        if (item.Type == CredentialTypeConstants.StateLicense && !string.IsNullOrWhiteSpace(facilityState))
        {
            if (string.Equals(credential.State?.Trim(), facilityState.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
            return item.AcceptsCompactLicense && compactMatch?.Invoke(credential) == true;
        }

        return true;
    }

    /// <summary>Lower is better. A verified credential beats one that is merely on file; a failed one is last.</summary>
    internal static int Rank(CredentialStatusConstants status) => status switch
    {
        CredentialStatusConstants.Verified => 0,
        CredentialStatusConstants.Expiring => 1,
        CredentialStatusConstants.Unverified => 2,
        CredentialStatusConstants.Expired => 3,
        CredentialStatusConstants.Flagged => 4,
        CredentialStatusConstants.Rejected => 5,
        _ => 6,
    };

    internal static ItemResult Classify(ItemFacts item, CredentialFacts? match, DateTime endDate)
    {
        if (match is null)
            return new ItemResult(item, null, GapKindConstants.Missing, null);

        // A declination counts only where the facility accepts one; elsewhere it is a gap, not a pass.
        if (match.Declined && !item.AcceptsDeclination)
            return new ItemResult(item, match, GapKindConstants.Flagged, null);

        switch (match.Status)
        {
            case CredentialStatusConstants.Flagged or CredentialStatusConstants.Rejected:
                return new ItemResult(item, match, GapKindConstants.Flagged, null);
            case CredentialStatusConstants.Expired:
                return new ItemResult(item, match, GapKindConstants.Expired, match.ExpiryDate);
        }

        if (item.MustBeVerified && match.Status is not (CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring))
            return new ItemResult(item, match, GapKindConstants.Unverified, null);

        if (item.MustBeValidThroughAssignmentEnd && match.ExpiryDate is { } expiry && expiry.Date < endDate.Date)
            return new ItemResult(item, match, GapKindConstants.ExpiresBeforeEnd, expiry);

        return new ItemResult(item, match, null, null);
    }

    /// <summary>
    /// Ready: nothing is wrong. At risk: only things that will lapse later, or items that still need checking when the start is
    /// close. Not ready: anything is missing, expired or flagged, or items are unchecked with time still to run.
    /// </summary>
    public static ReadinessStatusConstants Readiness(IEnumerable<ItemResult> results, DateTime startDate, DateTime today)
    {
        var gaps = results.Where(x => !x.Item.IsOptional && x.Gap is not null).Select(x => x.Gap!.Value).ToList();
        if (gaps.Count == 0) return ReadinessStatusConstants.Ready;

        if (gaps.All(x => x == GapKindConstants.ExpiresBeforeEnd))
            return ReadinessStatusConstants.AtRisk;

        var soon = (startDate.Date - today.Date).Days <= AtRiskWindowDays;
        if (soon && gaps.All(x => x is GapKindConstants.ExpiresBeforeEnd or GapKindConstants.Unverified))
            return ReadinessStatusConstants.AtRisk;

        return ReadinessStatusConstants.NotReady;
    }

    /// <summary>The words a clinician or a credentialer reads for a gap. <paramref name="what"/> is the requirement's name.</summary>
    public static string Describe(GapKindConstants gap, string what, DateTime? lapsesOn) => gap switch
    {
        GapKindConstants.Missing => $"{what}: not on file",
        GapKindConstants.Unverified => $"{what}: on file, not yet checked",
        GapKindConstants.ExpiresBeforeEnd => $"{what}: expires {lapsesOn:MMM d, yyyy}, before the assignment ends",
        GapKindConstants.Expired => $"{what}: expired {lapsesOn:MMM d, yyyy}",
        GapKindConstants.Flagged => $"{what}: needs review",
        _ => what,
    };

    /// <summary>A requirement's name for people: "Life-support certificate (ACLS)".</summary>
    public static string NameOf(CredentialTypeConstants type, string? subType)
    {
        var label = EnumNames.Display(type);
        return string.IsNullOrWhiteSpace(subType) ? label : $"{label} ({subType.Trim()})";
    }
}
