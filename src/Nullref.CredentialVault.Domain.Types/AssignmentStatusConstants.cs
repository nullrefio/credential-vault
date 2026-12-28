namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where an assignment is in its life. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum AssignmentStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Pending")]
    [Description("Being arranged; credentials still being gathered")]
    Pending = 1,

    [Display(Name = "Submitted")]
    [Description("The packet has gone to the facility")]
    Submitted = 2,

    [Display(Name = "Confirmed")]
    [Description("The facility has accepted the clinician")]
    Confirmed = 3,

    [Display(Name = "Active")]
    [Description("The clinician is working the assignment")]
    Active = 4,

    [Display(Name = "Completed")]
    [Description("The assignment has finished")]
    Completed = 5,

    [Display(Name = "Cancelled")]
    [Description("The assignment will not go ahead")]
    Cancelled = 6,
}
