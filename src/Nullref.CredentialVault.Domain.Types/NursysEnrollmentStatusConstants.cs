namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a nurse license stands in Nursys e-Notify, the service that tells us when a watched license changes or is disciplined.
/// Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum NursysEnrollmentStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Requested")]
    [Description("Verified through Nursys; waiting to be enrolled for change notices")]
    Requested = 1,

    [Display(Name = "Watched")]
    [Description("Enrolled in e-Notify; Nursys tells us when the license changes")]
    Enrolled = 2,

    [Display(Name = "Withdrawn")]
    [Description("No longer watched, because the license was removed from the record")]
    Withdrawn = 3,
}
