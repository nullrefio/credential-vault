namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a skills checklist assignment stands. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ChecklistStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Sent")]
    [Description("Assigned to the clinician, who has not started")]
    Sent = 1,

    [Display(Name = "In progress")]
    [Description("The clinician has saved some answers")]
    InProgress = 2,

    [Display(Name = "Submitted")]
    [Description("Signed and submitted by the clinician, waiting for review")]
    Submitted = 3,

    [Display(Name = "Reviewed")]
    [Description("Reviewed by a credentialer; the checklist is on file as a credential")]
    Reviewed = 4,

    [Display(Name = "Cancelled")]
    [Description("Withdrawn before it was reviewed")]
    Cancelled = 5,
}
