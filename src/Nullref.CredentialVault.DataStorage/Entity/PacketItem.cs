namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A credential included in a packet.
/// </summary>
public class PacketItem : AuditableEntityBase
{
    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed(name: "PacketItemPacketCredential", columnIndex: 0, isUnique: true)]
    public Guid PacketId { get; set; }

    [Required, Indexed(name: "PacketItemPacketCredential", columnIndex: 1, isUnique: true)]
    public Guid CredentialId { get; set; }

    [Required]
    public int SortOrder { get; set; }

    // Navigation properties
    public virtual Packet Packet { get; set; }
    public virtual Credential Credential { get; set; }
}
