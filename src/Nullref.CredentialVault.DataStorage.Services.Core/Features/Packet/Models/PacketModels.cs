using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;

/// <summary>A packet as staff see it. Never carries the token; that is shown once, on creation.</summary>
[ReadOnly(true)]
public class PacketModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Packet.Id))]
    public Guid PacketId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Packet.MaxLengthValues.Title)]
    public string Title { get; internal set; }

    [MaxLength(DbEntity.Packet.MaxLengthValues.RecipientNote)]
    public string? RecipientNote { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime CreatedTimestamp { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? RevokedTimestamp { get; internal set; }

    /// <summary>True when the link no longer opens: revoked or past its expiry.</summary>
    [Required]
    public bool IsClosed { get; internal set; }

    [Required]
    public int ItemCount { get; internal set; }

    [Required]
    public int ViewCount { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastViewedTimestamp { get; internal set; }

    public List<Guid> CredentialIds { get; internal set; } = [];

    /// <summary>Whether the facility can download the credentials' evidence files.</summary>
    [Required]
    public bool IncludeEvidence { get; internal set; }
}

/// <summary>The one response that carries the secret. The raw token is not recoverable afterwards.</summary>
[ReadOnly(true)]
public class CreatedPacketModel : AbstractValidatableModel, IModel
{
    [Required]
    public PacketModel Packet { get; internal set; }

    /// <summary>The 256-bit link token. Shown once; only its hash is stored.</summary>
    [Required]
    [MaxLength(200)]
    public string Token { get; internal set; }
}

public class CreatePacketModel : IValidatableObject, IModel
{
    public const int MaxCredentials = 50;

    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    [MaxLength(DbEntity.Packet.MaxLengthValues.Title)]
    [AutoTrim]
    public string Title { get; set; }

    [MaxLength(DbEntity.Packet.MaxLengthValues.RecipientNote)]
    [AutoTrim]
    public string? RecipientNote { get; set; }

    /// <summary>The credentials to include. Each must be this clinician's and currently Verified or Expiring.</summary>
    [Required]
    public List<Guid> CredentialIds { get; set; } = [];

    /// <summary>Days the link stays open. 1 to 90; 30 by default.</summary>
    [Range(1, 90)]
    [Required]
    public int ExpiresInDays { get; set; } = 30;

    /// <summary>Let the facility download the evidence files attached to these credentials. Off unless asked for.</summary>
    [Required]
    public bool IncludeEvidence { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (CredentialIds is not { Count: > 0 })
            yield return new ValidationResult("Choose at least one credential.", [nameof(CredentialIds)]);
        else if (CredentialIds.Count > MaxCredentials)
            yield return new ValidationResult($"A packet holds at most {MaxCredentials} credentials.", [nameof(CredentialIds)]);
        else if (CredentialIds.Distinct().Count() != CredentialIds.Count)
            yield return new ValidationResult("A credential can only be listed once.", [nameof(CredentialIds)]);
    }
}

[ReadOnly(true)]
public class PacketAccessModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid PacketAccessId { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime AccessedTimestamp { get; internal set; }

    [MaxLength(DbEntity.PacketAccess.MaxLengthValues.IpAddress)]
    public string? IpAddress { get; internal set; }

    [MaxLength(DbEntity.PacketAccess.MaxLengthValues.UserAgent)]
    public string? UserAgent { get; internal set; }

    /// <summary>Null for a view of the packet page; the file's id for a download.</summary>
    public Guid? CredentialDocumentId { get; internal set; }

    /// <summary>The file's name for a download, so the log reads without a second lookup.</summary>
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string? FileName { get; internal set; }
}

/// <summary>The anonymous request. The caller (the API) supplies the network details; the token is the credential.</summary>
public class ViewPacketModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(200)]
    public string Token { get; set; }

    [MaxLength(DbEntity.PacketAccess.MaxLengthValues.IpAddress)]
    public string? IpAddress { get; set; }

    [MaxLength(DbEntity.PacketAccess.MaxLengthValues.UserAgent)]
    public string? UserAgent { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>
/// What a facility sees: the clinician's identity, and for each credential in the packet its type, issuer, number, expiry,
/// <b>current</b> status and last verification. No internal notes and no other credentials. Evidence files are listed (and
/// downloadable) only when the packet was built with <see cref="IncludeEvidence"/>.
/// </summary>
[ReadOnly(true)]
public class PublicPacketModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.Packet.MaxLengthValues.Title)]
    public string Title { get; internal set; }

    [MaxLength(DbEntity.Packet.MaxLengthValues.RecipientNote)]
    public string? RecipientNote { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName + DbEntity.Clinician.MaxLengthValues.LastName + 1)]
    public string ClinicianName { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    public string? Npi { get; internal set; }
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Profession)]
    public string? Profession { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }

    /// <summary>When the page was produced; statuses are live, not a snapshot from when the packet was built.</summary>
    [Required]
    [LocalDateTimeRange]
    public LocalDateTime AsOfTimestamp { get; internal set; }

    /// <summary>True when the packet's evidence files can be downloaded; each item then lists its files.</summary>
    [Required]
    public bool IncludeEvidence { get; internal set; }

    public List<PublicPacketItemModel> Items { get; internal set; } = [];
}

[ReadOnly(true)]
public class PublicPacketItemModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; internal set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingBody)]
    public string? IssuingBody { get; internal set; }
    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    public string? IssuingState { get; internal set; }
    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    public string? Number { get; internal set; }
    [LocalDateRange]
    public LocalDate? ExpiryDate { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; internal set; }

    [EnumDataType(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants? VerifiedSource { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? VerifiedTimestamp { get; internal set; }

    /// <summary>Evidence files for this credential. Empty unless the packet allows evidence.</summary>
    public List<PublicPacketDocumentModel> Documents { get; internal set; } = [];
}

[ReadOnly(true)]
public class PublicPacketDocumentModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid CredentialDocumentId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string FileName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.ContentType)]
    public string ContentType { get; internal set; }

    [Required]
    public long SizeBytes { get; internal set; }
}

/// <summary>The anonymous request for one evidence file of a packet.</summary>
public class DownloadPacketDocumentModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(200)]
    public string Token { get; set; }

    [Required]
    public Guid CredentialDocumentId { get; set; }

    [MaxLength(DbEntity.PacketAccess.MaxLengthValues.IpAddress)]
    public string? IpAddress { get; set; }

    [MaxLength(DbEntity.PacketAccess.MaxLengthValues.UserAgent)]
    public string? UserAgent { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
