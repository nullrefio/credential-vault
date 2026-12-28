namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// The outcome recorded on a health or screening item. How an outcome is read depends on the item: a positive titer is immunity, a
/// positive TB test or drug screen needs review. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum HealthResultConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Positive or immune")]
    [Description("Positive: immune for a titer or vaccine, reactive for a TB test or drug screen")]
    Positive = 1,

    [Display(Name = "Negative")]
    [Description("Negative: not immune for a titer, not reactive for a TB test or drug screen")]
    Negative = 2,

    [Display(Name = "Clear")]
    [Description("Cleared: a background check, physical, fit test or a TB clearance with nothing to review")]
    Clear = 3,

    [Display(Name = "Consider")]
    [Description("The vendor asks the employer to consider the findings; a person decides")]
    Consider = 4,

    [Display(Name = "Adverse")]
    [Description("An adverse finding; a person decides")]
    Adverse = 5,

    [Display(Name = "Declined with exemption")]
    [Description("The clinician declined the item and holds an exemption, which a facility may accept")]
    DeclinedWithExemption = 6,
}
