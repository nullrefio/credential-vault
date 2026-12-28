namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// The outcome of one verification check. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum VerificationStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Pending")]
    [Description("Waiting for a person or a source")]
    Pending = 1,

    [Display(Name = "Verified")]
    [Description("The source confirmed the credential")]
    Verified = 2,

    [Display(Name = "Failed")]
    [Description("The source did not confirm the credential")]
    Failed = 3,

    [Display(Name = "Discrepancy")]
    [Description("The source disagrees with what was entered")]
    Discrepancy = 4,

    [Display(Name = "Not found in source")]
    [Description("The source has no record; this does not mean the credential is invalid")]
    NotFoundInSource = 5,
}
