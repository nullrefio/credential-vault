namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A key another system (the job board) presents in <c>X-Api-Key</c>. Only a hash is stored; the key itself is shown once, when it is issued.
/// </summary>
public class PartnerApiKey : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 100;
        public const int KeyPrefix = 12;
        public const int KeyHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    /// <summary>The first characters of the key, so staff can tell keys apart. Not enough to use it.</summary>
    [Required, MaxLength(MaxLengthValues.KeyPrefix)]
    public string KeyPrefix { get; set; } = string.Empty;

    /// <summary>SHA-256 of the key, hex. Unique.</summary>
    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.KeyHash)]
    public string KeyHash { get; set; } = string.Empty;

    public DateTime? LastUsedTimestamp { get; set; }

    public DateTime? RevokedTimestamp { get; set; }
}
