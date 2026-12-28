namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// Every view of a packet. Append-only.
/// </summary>
public class PacketAccess : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int IpAddress = 45;
        public const int UserAgent = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid PacketId { get; set; }

    [Required, Indexed]
    public DateTime AccessedTimestamp { get; set; } = DateTime.UtcNow;

    [MaxLength(MaxLengthValues.IpAddress)]
    public string? IpAddress { get; set; }

    [MaxLength(MaxLengthValues.UserAgent)]
    public string? UserAgent { get; set; }

    /// <summary>Null for a view of the packet page; the file's id for a download of one evidence file.</summary>
    [Indexed]
    public Guid? CredentialDocumentId { get; set; }

    // Navigation properties
    public virtual Packet Packet { get; set; }
}
