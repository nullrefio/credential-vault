namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// Expiring, expired, discrepancy or exclusion hit. DedupeKey stops a job raising the same alert twice.
/// </summary>
public class Alert : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Message = 500;
        public const int DedupeKey = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Indexed]
    public Guid? CredentialId { get; set; }

    [Required, Indexed, EnumConstraint(typeof(AlertTypeConstants))]
    public AlertTypeConstants Type { get; set; } = AlertTypeConstants.Unknown;

    [Required, MaxLength(MaxLengthValues.Message)]
    public string Message { get; set; } = string.Empty;

    [Required, Indexed, MaxLength(MaxLengthValues.DedupeKey)]
    public string DedupeKey { get; set; } = string.Empty;

    [Required]
    public DateTime RaisedTimestamp { get; set; } = DateTime.UtcNow;

    public Guid? AssignedToUserId { get; set; }

    public Guid? AcknowledgedByUserId { get; set; }

    public DateTime? AcknowledgedTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Credential? Credential { get; set; }
}
