using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;

/// <summary>A signature record: who signed what, the words agreed to, the hash of the exact content and when. Append-only.</summary>
[ReadOnly(true)]
public class SignatureModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Signature.Id))]
    public Guid SignatureId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.EntityType)]
    public string EntityType { get; internal set; }

    [Required]
    public Guid EntityId { get; internal set; }

    [Required]
    public int Version { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.TypedName)]
    public string TypedName { get; internal set; }

    /// <summary>The signer drew a signature as well as typing their name.</summary>
    [Required]
    public bool HasDrawnSignature { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.ConsentText)]
    public string ConsentText { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.ContentSha256)]
    public string ContentSha256 { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime SignedTimestamp { get; internal set; }

    [Required]
    public bool SignedByStaff { get; internal set; }

    [MaxLength(DbEntity.Signature.MaxLengthValues.IpAddress)]
    public string? IpAddress { get; internal set; }
}

/// <summary>The disclosure text to show, and the clinician's latest signature on it (if any).</summary>
[ReadOnly(true)]
public class FcraDisclosureModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(200)]
    public string Title { get; internal set; }

    [Required]
    [MaxLength(4000)]
    public string Text { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.ConsentText)]
    public string ConsentText { get; internal set; }

    [Required]
    public int Version { get; internal set; }

    /// <summary>Their signature on the current version, or null when it has not been signed.</summary>
    public SignatureModel? Signature { get; internal set; }
}

/// <summary>What a clinician sends to sign: their typed name and, optionally, a drawn signature as a PNG.</summary>
public class SignModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.TypedName)]
    [AutoTrim]
    public string TypedName { get; set; }

    /// <summary>A PNG as base64 (no data-URL prefix). Empty means the typed name is the signature.</summary>
    [MaxLength(400_000)]
    public string? DrawnSignaturePng { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TypedName) || TypedName.Trim().Length < 2)
            yield return new ValidationResult("Type your full name to sign.", [nameof(TypedName)]);
    }
}

/// <summary>Everything a signing service hands the signature writer.</summary>
public sealed record SignatureRequest(Guid ClinicianId, string EntityType, Guid EntityId, int Version, string Content, string ConsentText, string TypedName, string? DrawnSignaturePng);
