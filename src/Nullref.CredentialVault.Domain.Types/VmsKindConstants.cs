namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// How a facility takes credential packets from a vendor management system. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum VmsKindConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "None")]
    [Description("The facility has no vendor management system")]
    None = 1,

    [Display(Name = "Generic")]
    [Description("A generic vendor management system connector")]
    Generic = 2,
}
