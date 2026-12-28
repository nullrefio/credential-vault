namespace Nullref.CredentialVault.Integrations.Hirehub.Models;

/// <summary>The one-word answer a hiring system wants: can this clinician be placed on what the vault knows?</summary>
public enum CredentialStanding
{
    /// <summary>Nothing on file, or something is still unchecked.</summary>
    Incomplete = 0,

    /// <summary>Every credential on file is verified and current.</summary>
    Verified = 1,

    /// <summary>Verified, but at least one credential expires within the alert window.</summary>
    Expiring = 2,

    /// <summary>Something is expired, rejected or flagged, or an exclusion list names the clinician.</summary>
    Blocked = 3,
}

/// <summary>A clinician's roll-up for HireHub. Counts only; no numbers, issuers or documents leave the vault this way.</summary>
public sealed class CredentialSummary
{
    public Guid ClinicianId { get; init; }
    public CredentialStanding Standing { get; init; }
    public int Total { get; init; }
    public int Verified { get; init; }
    public int Expiring { get; init; }
    public int Blocked { get; init; }
    public int Unverified { get; init; }
    public bool ExclusionListed { get; init; }
    public DateTime AsOfUtc { get; init; }
}
