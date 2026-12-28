namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// What one call to an outside system came to. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum IntegrationOutcomeConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Succeeded")]
    [Description("The other system took it")]
    Succeeded = 1,

    [Display(Name = "Failed")]
    [Description("The other system refused it or could not be reached")]
    Failed = 2,

    [Display(Name = "Skipped")]
    [Description("Nothing was sent, on purpose")]
    Skipped = 3,
}
