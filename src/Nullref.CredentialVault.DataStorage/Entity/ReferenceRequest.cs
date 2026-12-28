namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A reference requested from a referee through an emailed private link. Only the token hash is stored.
/// </summary>
public class ReferenceRequest : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int RefereeName = 200;
        public const int RefereeEmail = 254;
        public const int TokenHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Indexed]
    public Guid? CredentialId { get; set; }

    [Required, MaxLength(MaxLengthValues.RefereeName)]
    public string RefereeName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.RefereeEmail)]
    public string RefereeEmail { get; set; } = string.Empty;

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.TokenHash)]
    public string TokenHash { get; set; } = string.Empty;

    [Required, Indexed, EnumConstraint(typeof(ReferenceStatusConstants))]
    public ReferenceStatusConstants Status { get; set; } = ReferenceStatusConstants.Requested;

    [Required]
    public DateTime RequestedTimestamp { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime ExpiresTimestamp { get; set; } = DateTime.UtcNow;

    public DateTime? RespondedTimestamp { get; set; }

    public Guid? VerifiedByUserId { get; set; }

    /// <summary>jsonb, see <see cref="ReferenceResponses"/>.</summary>
    public ReferenceResponses? Responses { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Credential? Credential { get; set; }
}

/// <summary>The answers a referee gave. Stored as jsonb on <see cref="ReferenceRequest"/>.</summary>
[ModelIgnore]
public class ReferenceResponses
{
    public readonly struct MaxLengthValues
    {
        public const int Relationship = 200;
        public const int HowLong = 100;
    }

    [MaxLength(MaxLengthValues.Relationship)]
    public string? Relationship { get; set; }

    [MaxLength(MaxLengthValues.HowLong)]
    public string? HowLong { get; set; }

    public int? Rating { get; set; }

    public bool? WouldRecommend { get; set; }

    [MaxLengthUnbounded]
    public string? Comments { get; set; }
}
