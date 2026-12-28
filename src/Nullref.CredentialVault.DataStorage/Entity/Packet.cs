namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A shareable bundle of verified credentials, opened by a facility through a private link. Only the token hash is stored.
/// </summary>
public class Packet : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Title = 200;
        public const int RecipientNote = 500;
        public const int TokenHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, MaxLength(MaxLengthValues.Title)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.RecipientNote)]
    public string? RecipientNote { get; set; }

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.TokenHash)]
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    public DateTime ExpiresTimestamp { get; set; } = DateTime.UtcNow;

    public DateTime? RevokedTimestamp { get; set; }

    [Required]
    public Guid CreatedByUserId { get; set; }

    /// <summary>When true the facility may also download the evidence files attached to the packet's credentials. Off by default: a scan of a licence is more than a status.</summary>
    [Required]
    public bool IncludeEvidence { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual ICollection<PacketItem> PacketItemList { get; set; } = [];
    public virtual ICollection<PacketAccess> PacketAccessList { get; set; } = [];
}
