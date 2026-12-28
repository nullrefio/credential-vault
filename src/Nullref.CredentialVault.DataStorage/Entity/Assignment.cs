namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A clinician placed, or about to be placed, at a facility for a period. <see cref="ReadinessStatus"/> is derived from the
/// requirement set and the clinician's credentials and is set only by RecomputeAssignmentReadiness.
/// </summary>
public class Assignment : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Unit = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, Indexed]
    public Guid FacilityId { get; set; }

    [Required, Indexed]
    public Guid RequirementSetId { get; set; }

    [MaxLength(MaxLengthValues.Unit)]
    public string? Unit { get; set; }

    [Required, Indexed]
    public DateTime StartDate { get; set; }

    [Required, Indexed]
    public DateTime EndDate { get; set; }

    [Required, Indexed, EnumConstraint(typeof(AssignmentStatusConstants))]
    public AssignmentStatusConstants Status { get; set; } = AssignmentStatusConstants.Pending;

    /// <summary>Visible only to a seat that may see Insights. Pay rates are never stored.</summary>
    public decimal? BillRateHourly { get; set; }

    public decimal? HoursPerWeek { get; set; }

    /// <summary>Set the first time readiness becomes Ready. Feeds time to clear.</summary>
    public DateTime? ClearedTimestamp { get; set; }

    [Required, Indexed, EnumConstraint(typeof(ReadinessStatusConstants))]
    public ReadinessStatusConstants ReadinessStatus { get; set; } = ReadinessStatusConstants.Unknown;

    [Required]
    public DateTime ReadinessTimestamp { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Facility Facility { get; set; }
    public virtual RequirementSet RequirementSet { get; set; }
    public virtual ICollection<AssignmentGap> AssignmentGapList { get; set; } = [];
}
