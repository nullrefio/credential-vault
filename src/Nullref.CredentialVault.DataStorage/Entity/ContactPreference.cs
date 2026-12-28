namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// How a clinician may be contacted. Texts go only to a clinician with a recorded opt-in: when, where and the exact consent text
/// they were shown (TCPA and carrier rules). A STOP reply, or the clinician's own switch, clears it at once. No row means email
/// on and texts off.
/// </summary>
public class ContactPreference : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int SmsOptInSource = 100;
        public const int SmsConsentText = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed(isUnique: true)]
    public Guid ClinicianId { get; set; }

    [Required]
    public bool EmailOptIn { get; set; } = true;

    public DateTime? EmailOptOutTimestamp { get; set; }

    [Required]
    public bool SmsOptIn { get; set; }

    public DateTime? SmsOptInTimestamp { get; set; }

    /// <summary>Where the consent was given, e.g. <c>Clinician settings</c>.</summary>
    [MaxLength(MaxLengthValues.SmsOptInSource)]
    public string? SmsOptInSource { get; set; }

    /// <summary>The exact wording shown when they opted in.</summary>
    [MaxLength(MaxLengthValues.SmsConsentText)]
    public string? SmsConsentText { get; set; }

    public DateTime? SmsOptOutTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
}
