namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// Append-only: one row each time an assignment's readiness changes, written in the same save as the change. It is the record
/// that tells how long clearance took and which placements were rescued.
/// </summary>
public class AssignmentReadinessEvent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int GapSummary = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid AssignmentId { get; set; }

    [Required, EnumConstraint(typeof(ReadinessStatusConstants))]
    public ReadinessStatusConstants FromReadiness { get; set; } = ReadinessStatusConstants.Unknown;

    [Required, EnumConstraint(typeof(ReadinessStatusConstants))]
    public ReadinessStatusConstants ToReadiness { get; set; } = ReadinessStatusConstants.Unknown;

    [Required, MaxLength(MaxLengthValues.GapSummary)]
    public string GapSummary { get; set; } = string.Empty;

    [Required, Indexed]
    public DateTime OccurredTimestamp { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual Assignment Assignment { get; set; }
}
