namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// File metadata. The bytes live behind IDocumentStore, never in PostgreSQL.
/// </summary>
public class CredentialDocument : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int StorageKey = 500;
        public const int FileName = 260;
        public const int ContentType = 150;
        public const int Sha256 = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Indexed]
    public Guid? CredentialId { get; set; }

    [Required, MaxLength(MaxLengthValues.StorageKey)]
    public string StorageKey { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.FileName)]
    public string FileName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.ContentType)]
    public string ContentType { get; set; } = string.Empty;

    [Required]
    public long SizeBytes { get; set; }

    [Required, MaxLength(MaxLengthValues.Sha256)]
    public string Sha256 { get; set; } = string.Empty;

    /// <summary>Staff or clinician id; a bare id with no foreign key.</summary>
    [Required]
    public Guid UploadedByUserId { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Credential? Credential { get; set; }
}
