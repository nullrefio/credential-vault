namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// How far a state has got with a licensure compact. Stored as its underlying <c>int</c>, so the numeric values are contractual:
/// append, never renumber or reuse.
/// </summary>
public enum CompactImplementationConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Implemented")]
    [Description("Compact licenses are issued and honoured")]
    Implemented = 1,

    [Display(Name = "Enacted, not yet implemented")]
    [Description("The state has joined the compact but compact licenses are not available yet")]
    NotYetImplemented = 2,
}
