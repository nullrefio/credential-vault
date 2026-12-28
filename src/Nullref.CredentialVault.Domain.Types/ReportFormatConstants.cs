namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// The file format of an export. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ReportFormatConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "CSV")]
    [Description("A spreadsheet file")]
    Csv = 1,

    [Display(Name = "PDF")]
    [Description("A document for reading or printing")]
    Pdf = 2,
}
