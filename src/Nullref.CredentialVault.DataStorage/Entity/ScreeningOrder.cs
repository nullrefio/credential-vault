namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A background check or drug screen ordered for a clinician through a screening vendor. Holds the outcome and dates only; the vendor keeps the
/// report. When it completes it writes the matching credential and a verification (source ScreeningVendor).
/// </summary>
public class ScreeningOrder : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Vendor = 50;
        public const int VendorReference = 100;
        public const int Package = 100;
        public const int Note = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(ScreeningKindConstants))]
    public ScreeningKindConstants Kind { get; set; }

    [Required, MaxLength(MaxLengthValues.Vendor)]
    public string Vendor { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.VendorReference)]
    public string VendorReference { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Package)]
    public string Package { get; set; } = string.Empty;

    [Required, Indexed, EnumConstraint(typeof(ScreeningStatusConstants))]
    public ScreeningStatusConstants Status { get; set; } = ScreeningStatusConstants.Ordered;

    /// <summary>Unknown until complete; then Clear, Consider, Negative or Adverse.</summary>
    [Required, EnumConstraint(typeof(HealthResultConstants))]
    public HealthResultConstants Outcome { get; set; } = HealthResultConstants.Unknown;

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    [Required]
    public Guid OrderedByUserId { get; set; }

    [Required]
    public DateTime OrderedTimestamp { get; set; }

    public DateTime? CompletedTimestamp { get; set; }

    /// <summary>The credential the result was written to.</summary>
    public Guid? CredentialId { get; set; }

    /// <summary>Staff confirmed the clinician's signed FCRA disclosure and authorization was on file when a background check was ordered.</summary>
    public DateTime? AuthorizationConfirmedTimestamp { get; set; }

    /// <summary>The clinician's signed FCRA disclosure and authorization this order relied on, when they signed one in the app.</summary>
    public Guid? SignatureId { get; set; }

    public virtual Clinician Clinician { get; set; } = null!;
}
