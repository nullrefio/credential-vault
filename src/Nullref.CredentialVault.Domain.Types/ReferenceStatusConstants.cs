namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a reference request stands. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ReferenceStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Requested")]
    [Description("Link emailed to the referee")]
    Requested = 1,

    [Display(Name = "Received")]
    [Description("The referee submitted the form")]
    Received = 2,

    [Display(Name = "Verified")]
    [Description("Staff reviewed and accepted the response")]
    Verified = 3,

    [Display(Name = "Declined")]
    [Description("The referee declined")]
    Declined = 4,

    [Display(Name = "Expired")]
    [Description("The link expired unused")]
    Expired = 5,
}
