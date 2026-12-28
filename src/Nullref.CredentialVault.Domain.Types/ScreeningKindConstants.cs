namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// What a screening order is for. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ScreeningKindConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Background check")]
    [Description("A criminal background check run by a screening vendor")]
    BackgroundCheck = 1,

    [Display(Name = "Drug screen")]
    [Description("A drug screen run by a screening vendor")]
    DrugScreen = 2,
}
