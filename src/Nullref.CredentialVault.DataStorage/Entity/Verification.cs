namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One check of one credential. Append-only: never updated or deleted.
/// </summary>
public class Verification : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int RawResponseHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid CredentialId { get; set; }

    [Required, Indexed, EnumConstraint(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants Source { get; set; } = VerificationSourceConstants.Unknown;

    [Required, Indexed, EnumConstraint(typeof(VerificationStatusConstants))]
    public VerificationStatusConstants Status { get; set; } = VerificationStatusConstants.Unknown;

    [Required]
    public DateTime CheckedTimestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Null when the check was automated.</summary>
    public Guid? CheckedByUserId { get; set; }

    [Indexed]
    public Guid? EvidenceDocumentId { get; set; }

    [MaxLength(MaxLengthValues.RawResponseHash)]
    public string? RawResponseHash { get; set; }

    [MaxLengthUnbounded]
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Credential Credential { get; set; }
    public virtual CredentialDocument? EvidenceDocument { get; set; }
}
