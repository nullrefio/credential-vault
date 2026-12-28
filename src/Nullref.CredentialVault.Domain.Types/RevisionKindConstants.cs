namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// What happened to a credential in a revision row. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum RevisionKindConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Added")]
    [Description("The credential was added")]
    Created = 1,

    [Display(Name = "Edited")]
    [Description("Its details were changed")]
    Updated = 2,

    [Display(Name = "Removed")]
    [Description("The credential was removed")]
    Deleted = 3,
}
