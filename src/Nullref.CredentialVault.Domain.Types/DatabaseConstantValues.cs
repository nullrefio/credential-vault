namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Database-wide names that more than one layer needs to agree on.
/// </summary>
public static class DatabaseConstantValues
{
    /// <summary>The case- and accent-insensitive ICU collation every string column uses.</summary>
    public const string CollationName = "ci_collation";
}
