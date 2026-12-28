namespace Nullref.CredentialVault.Integrations.Hirehub.Utilities;

/// <summary>
/// Turns a clinician's credential statuses into the single <see cref="CredentialStanding"/> HireHub shows. Pure, so the
/// rule is testable without a database. A listed exclusion outranks everything: nobody is placeable while on a list.
/// </summary>
public static class CredentialRollup
{
    public static CredentialSummary Summarise(
        Guid clinicianId,
        IReadOnlyCollection<CredentialStatusConstants> statuses,
        bool exclusionListed,
        DateTime asOfUtc)
    {
        var verified = statuses.Count(s => s == CredentialStatusConstants.Verified);
        var expiring = statuses.Count(s => s == CredentialStatusConstants.Expiring);
        var blocked = statuses.Count(s => s is CredentialStatusConstants.Expired or CredentialStatusConstants.Flagged or CredentialStatusConstants.Rejected);
        var unverified = statuses.Count - verified - expiring - blocked;

        var standing =
            exclusionListed || blocked > 0 ? CredentialStanding.Blocked
            : statuses.Count == 0 || unverified > 0 ? CredentialStanding.Incomplete
            : expiring > 0 ? CredentialStanding.Expiring
            : CredentialStanding.Verified;

        return new CredentialSummary
        {
            ClinicianId = clinicianId,
            Standing = standing,
            Total = statuses.Count,
            Verified = verified,
            Expiring = expiring,
            Blocked = blocked,
            Unverified = unverified,
            ExclusionListed = exclusionListed,
            AsOfUtc = asOfUtc,
        };
    }
}
