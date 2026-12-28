namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One click-to-sign record (ESIGN/UETA style): who signed what, the words they agreed to, a SHA-256 of the exact content signed, when, and from where.
/// Append-only: nothing updates or deletes a row; signing a new version of the same thing writes a new row.
/// </summary>
public class Signature : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int EntityType = 50;
        public const int TypedName = 200;
        public const int ImageStorageKey = 300;
        public const int ConsentText = 1000;
        public const int ContentSha256 = 64;
        public const int IpAddress = 45;
        public const int UserAgent = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>The clinician the signed thing is about (and, for a clinician signing, the signer).</summary>
    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    /// <summary>The user who signed: the clinician, or a staff seat signing a review.</summary>
    [Required]
    public Guid SignerUserId { get; set; }

    [Required]
    public bool SignerIsStaff { get; set; }

    /// <summary>What was signed: <c>FcraDisclosure</c>, <c>ChecklistAssignment</c> or <c>Attestation</c>.</summary>
    [Required, Indexed, MaxLength(MaxLengthValues.EntityType)]
    public string EntityType { get; set; } = string.Empty;

    [Required, Indexed]
    public Guid EntityId { get; set; }

    /// <summary>The version of the signed text. A new version is a new signature.</summary>
    [Required]
    public int Version { get; set; }

    [Required, MaxLength(MaxLengthValues.TypedName)]
    public string TypedName { get; set; } = string.Empty;

    /// <summary>The drawn signature (PNG) in the document store, when the signer drew one rather than using the typed name.</summary>
    [MaxLength(MaxLengthValues.ImageStorageKey)]
    public string? ImageStorageKey { get; set; }

    [Required, MaxLength(MaxLengthValues.ConsentText)]
    public string ConsentText { get; set; } = string.Empty;

    /// <summary>SHA-256 (lower-case hex) of the exact content shown and the answers given, plus the consent text.</summary>
    [Required, MaxLength(MaxLengthValues.ContentSha256)]
    public string ContentSha256 { get; set; } = string.Empty;

    [Required, Indexed]
    public DateTime SignedTimestamp { get; set; }

    [MaxLength(MaxLengthValues.IpAddress)]
    public string? IpAddress { get; set; }

    [MaxLength(MaxLengthValues.UserAgent)]
    public string? UserAgent { get; set; }

    public virtual Clinician Clinician { get; set; } = null!;
}
