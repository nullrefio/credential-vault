namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A password-reset link. Only the hash is stored; a wrong, expired or used token gets the same response.
/// </summary>
public class PasswordResetToken : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int TokenHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>Staff or clinician id; a bare id with no foreign key.</summary>
    [Required, Indexed]
    public Guid UserId { get; set; }

    [Required]
    public bool IsStaff { get; set; }

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.TokenHash)]
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    public DateTime ExpiresTimestamp { get; set; } = DateTime.UtcNow;

    public DateTime? UsedTimestamp { get; set; }
}
