namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// How long a health item stays valid. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum HealthValidityKindConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Does not expire")]
    [Description("Valid for life, for example a titer")]
    None = 1,

    [Display(Name = "Months")]
    [Description("Valid for a number of months from the result date")]
    Months = 2,

    [Display(Name = "Days")]
    [Description("Valid for a number of days from the result date")]
    Days = 3,

    [Display(Name = "Until season end")]
    [Description("Valid until the end of the season (for example 31 March for influenza)")]
    SeasonEnd = 4,
}
