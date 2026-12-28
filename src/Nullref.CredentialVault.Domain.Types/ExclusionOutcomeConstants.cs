namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// The result of checking one clinician against one exclusion list. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ExclusionOutcomeConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Clear")]
    [Description("Not listed")]
    Clear = 1,

    [Display(Name = "Listed")]
    [Description("Listed on the exclusion list")]
    Listed = 2,

    [Display(Name = "Manual review needed")]
    [Description("No NPI, or a name-only match; a person must check and record evidence")]
    ManualReviewNeeded = 3,
}
