namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A nurse license being watched through Nursys e-Notify. Created in the same save as the Nursys verification that makes the license
/// watchable (status Requested); the Nursys sweep enrolls it, reads the change notices and withdraws it when the license is removed.
/// One row per license.
/// </summary>
public class NursysEnrollment : AuditableEntityBase
{
    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, Indexed(isUnique: true)]
    public Guid CredentialId { get; set; }

    [Required, Indexed, EnumConstraint(typeof(NursysEnrollmentStatusConstants))]
    public NursysEnrollmentStatusConstants Status { get; set; } = NursysEnrollmentStatusConstants.Requested;

    /// <summary>When Nursys accepted the enrollment. Null while it is still only requested.</summary>
    public DateTime? EnrolledTimestamp { get; set; }

    /// <summary>The last time Nursys reported a change or discipline on this license.</summary>
    public DateTime? LastNotificationTimestamp { get; set; }

    public virtual Clinician Clinician { get; set; } = null!;
    public virtual Credential Credential { get; set; } = null!;
}
