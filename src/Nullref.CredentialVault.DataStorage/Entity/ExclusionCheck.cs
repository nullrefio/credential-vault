namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One clinician checked against one exclusion list, as returned by NpiData. Append-only.
/// </summary>
public class ExclusionCheck : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ListName = 100;
        public const int Detail = 500;
        public const int RawResponseHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, MaxLength(MaxLengthValues.ListName)]
    public string ListName { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants Source { get; set; } = VerificationSourceConstants.Unknown;

    [Required, Indexed, EnumConstraint(typeof(ExclusionOutcomeConstants))]
    public ExclusionOutcomeConstants Outcome { get; set; } = ExclusionOutcomeConstants.Unknown;

    [Required]
    public DateTime CheckedTimestamp { get; set; } = DateTime.UtcNow;

    public Guid? CheckedByUserId { get; set; }

    [Indexed]
    public Guid? EvidenceDocumentId { get; set; }

    [MaxLength(MaxLengthValues.Detail)]
    public string? Detail { get; set; }

    [MaxLength(MaxLengthValues.RawResponseHash)]
    public string? RawResponseHash { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual CredentialDocument? EvidenceDocument { get; set; }
}
