namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Why a requirement is not met. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum GapKindConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Missing")]
    [Description("Nothing on file meets the requirement")]
    Missing = 1,

    [Display(Name = "Unverified")]
    [Description("On file but not yet checked")]
    Unverified = 2,

    [Display(Name = "Expires before the end")]
    [Description("Valid today but lapses before the assignment ends")]
    ExpiresBeforeEnd = 3,

    [Display(Name = "Expired")]
    [Description("The best match has expired")]
    Expired = 4,

    [Display(Name = "Flagged")]
    [Description("The best match was flagged or rejected")]
    Flagged = 5,
}
