namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// The current standing of a credential. Derived from the latest verification plus expiry by one service method, never set directly. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum CredentialStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Unverified")]
    [Description("Entered and not yet checked")]
    Unverified = 1,

    [Display(Name = "Verified")]
    [Description("Checked against a source and current")]
    Verified = 2,

    [Display(Name = "Expiring")]
    [Description("Verified, but expires within the alert window")]
    Expiring = 3,

    [Display(Name = "Expired")]
    [Description("Past its expiry date")]
    Expired = 4,

    [Display(Name = "Flagged")]
    [Description("A check found a discrepancy, discipline or exclusion")]
    Flagged = 5,

    [Display(Name = "Rejected")]
    [Description("Checked and found not to hold")]
    Rejected = 6,
}
