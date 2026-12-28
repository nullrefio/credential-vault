namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A clinician's packet sent to a facility's vendor management system for one assignment. The history is every status the system has
/// reported, oldest first.
/// </summary>
public class VmsSubmission : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int FacilityCode = 100;
        public const int Reference = 100;
        public const int Note = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid AssignmentId { get; set; }

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    public Guid? PacketId { get; set; }

    [Required, EnumConstraint(typeof(VmsKindConstants))]
    public VmsKindConstants Kind { get; set; } = VmsKindConstants.Generic;

    [MaxLength(MaxLengthValues.FacilityCode)]
    public string? FacilityCode { get; set; }

    [MaxLength(MaxLengthValues.Reference)]
    public string? Reference { get; set; }

    [Required, Indexed, EnumConstraint(typeof(VmsStatusConstants))]
    public VmsStatusConstants Status { get; set; } = VmsStatusConstants.Submitted;

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    public Guid? SubmittedByUserId { get; set; }

    [Required]
    public DateTime SubmittedTimestamp { get; set; }

    public DateTime? LastCheckedTimestamp { get; set; }

    public List<VmsHistoryEntry>? History { get; set; }

    public virtual Assignment Assignment { get; set; } = null!;
}

[ModelIgnore]
public class VmsHistoryEntry
{
    public VmsStatusConstants Status { get; set; }

    public DateTime At { get; set; }

    [MaxLength(300)]
    public string? Note { get; set; }
}
