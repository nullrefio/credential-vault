namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a document reading stands. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ExtractionStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Ready")]
    [Description("Fields were read and are waiting for a person to confirm them")]
    Ready = 1,

    [Display(Name = "Not read")]
    [Description("The reader found nothing it could stand behind, or none is set up; the person types the values")]
    NotRead = 2,

    [Display(Name = "Accepted")]
    [Description("A person confirmed the values and they were written to a credential")]
    Accepted = 3,

    [Display(Name = "Dismissed")]
    [Description("A person chose to type the values themselves")]
    Dismissed = 4,
}
