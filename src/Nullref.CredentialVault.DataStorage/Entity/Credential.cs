namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One tracked item: a license, certification, registration, certificate, reference or document. <see cref="Status"/> is derived from the latest <see cref="Verification"/> plus expiry and is set only by RecomputeCredentialStatus.
/// </summary>
public class Credential : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int IssuingBody = 200;
        public const int IssuingState = 2;
        public const int Number = 100;
        public const int SubType = 50;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, Indexed, EnumConstraint(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; set; } = CredentialTypeConstants.Unknown;

    /// <summary>The kind within the type, for example ACLS or BLS for a life-support certificate, MMR for an immunization. Matched without regard to case.</summary>
    [MaxLength(MaxLengthValues.SubType)]
    public string? SubType { get; set; }

    /// <summary>Issuing state or body.</summary>
    [MaxLength(MaxLengthValues.IssuingBody)]
    public string? IssuingBody { get; set; }

    [MaxLength(MaxLengthValues.IssuingState)]
    public string? IssuingState { get; set; }

    [MaxLength(MaxLengthValues.Number)]
    public string? Number { get; set; }

    public DateTime? IssueDate { get; set; }

    [Indexed]
    public DateTime? ExpiryDate { get; set; }

    /// <summary>The outcome recorded on a health or screening item (immunization, TB test, drug screen, background check, fit test, physical). Unknown (none) on other credentials.</summary>
    [Required, EnumConstraint(typeof(HealthResultConstants))]
    public HealthResultConstants Result { get; set; } = HealthResultConstants.Unknown;

    /// <summary>The day the test was read, the vaccine given or the screen completed. An expiry is worked out from it when none is typed.</summary>
    public DateTime? ResultDate { get; set; }

    /// <summary>A nurse license that is honoured in every state of the Nurse Licensure Compact, as Nursys reports it or a person recorded it.</summary>
    [Required]
    public bool IsMultistate { get; set; }

    /// <summary>The compact home state of a multistate license (the issuing state, in upper case). Null when the license is single-state.</summary>
    [MaxLength(MaxLengthValues.IssuingState)]
    public string? CompactJurisdiction { get; set; }

    [Required, Indexed, EnumConstraint(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; set; } = CredentialStatusConstants.Unverified;

    [Required]
    public DateTime StatusTimestamp { get; set; } = DateTime.UtcNow;

    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual ICollection<Verification> VerificationList { get; set; } = [];
    public virtual ICollection<CredentialDocument> CredentialDocumentList { get; set; } = [];
}
