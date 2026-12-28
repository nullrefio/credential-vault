namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a submission to a facility's vendor management system stands. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum VmsStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Submitted")]
    [Description("Sent; the facility has not answered yet")]
    Submitted = 1,

    [Display(Name = "Accepted")]
    [Description("The facility's system accepted the packet")]
    Accepted = 2,

    [Display(Name = "Needs info")]
    [Description("The facility's system asked for something more; see the note")]
    NeedsInfo = 3,

    [Display(Name = "Rejected")]
    [Description("The facility's system rejected the packet")]
    Rejected = 4,

    [Display(Name = "Not sent")]
    [Description("The connector could not send it; see the note")]
    NotSent = 5,
}
