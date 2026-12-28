namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a screening order stands. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ScreeningStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Ordered")]
    [Description("Placed with the vendor; the clinician has not been invited yet")]
    Ordered = 1,

    [Display(Name = "Invited")]
    [Description("The clinician has been invited to start")]
    Invited = 2,

    [Display(Name = "In progress")]
    [Description("The clinician has started; the vendor is working")]
    InProgress = 3,

    [Display(Name = "Complete")]
    [Description("The vendor has reported an outcome")]
    Complete = 4,

    [Display(Name = "Cancelled")]
    [Description("Cancelled by staff before it completed")]
    Cancelled = 5,
}
