namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A clinician whose credentials are tracked. No SSN or date of birth is ever stored (exclusion matching is by NPI, through NpiData).
/// </summary>
public class Clinician : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Npi = 10;
        public const int FirstName = 100;
        public const int LastName = 100;
        public const int Profession = 100;
        public const int Email = 254;
        public const int Phone = 50;
        public const int PasswordHash = 500;
        public const int TimeZone = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>Null for a clinician with no NPI; exclusion checks then need a manual review.</summary>
    [Indexed, MaxLength(MaxLengthValues.Npi)]
    public string? Npi { get; set; }

    [Required, MaxLength(MaxLengthValues.FirstName)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.LastName)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Profession)]
    public string? Profession { get; set; }

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.Email)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Phone)]
    public string? Phone { get; set; }

    [Required, Indexed]
    public Guid BrandId { get; set; }

    /// <summary>Null when the clinician has no login.</summary>
    [MaxLength(MaxLengthValues.PasswordHash)]
    public string? PasswordHash { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// IANA zone for quiet hours (reminders go out 09:00 to 19:00 local). Null derives it from the state of the primary license,
    /// then from <c>Messaging:DefaultTimeZone</c>.
    /// </summary>
    [MaxLength(MaxLengthValues.TimeZone)]
    public string? TimeZone { get; set; }

    /// <summary>True for a row made by MockData. Gates the simulated verifiers: a simulated adapter never touches a real person's record.</summary>
    [Required]
    public bool IsDemo { get; set; }

    /// <summary>
    /// Set once, by the credential status recompute, the first time every credential the clinician holds is Verified and current.
    /// Feeds "time to clear" on the Insights dashboard.
    /// </summary>
    public DateTime? FirstClearedTimestamp { get; set; }

    public DateTime? DeletedAt { get; set; }

    public Guid? DeletedByUserId { get; set; }

    // Navigation properties
    public virtual Brand Brand { get; set; }
}
