using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Models;

/// <summary>A statement a clinician reads and signs: HIPAA, bloodborne pathogens, fire safety, orientation, code of conduct.</summary>
[ReadOnly(true)]
public class AttestationTemplateModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.AttestationTemplate.Id))]
    public Guid AttestationTemplateId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.AttestationTemplate.MaxLengthValues.Name)]
    public string Name { get; internal set; }

    [Required]
    [MaxLength(DbEntity.AttestationTemplate.MaxLengthValues.Body)]
    public string Body { get; internal set; }

    [Required]
    public int Version { get; internal set; }

    [Required]
    public bool RequiresSignature { get; internal set; }

    public int? ValidityMonths { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }
}

/// <summary>One attestation as one clinician stands with it: signed and current, due, or not yet signed.</summary>
[ReadOnly(true)]
public class ClinicianAttestationModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.AttestationTemplate.Id))]
    public Guid AttestationTemplateId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.AttestationTemplate.MaxLengthValues.Name)]
    public string Name { get; internal set; }

    [Required]
    [MaxLength(DbEntity.AttestationTemplate.MaxLengthValues.Body)]
    public string Body { get; internal set; }

    [Required]
    public int Version { get; internal set; }

    /// <summary>NotSigned, Signed or Due (expired, or the wording has changed since they signed).</summary>
    [Required]
    [MaxLength(20)]
    public string Standing { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? SignedTimestamp { get; internal set; }

    [LocalDateRange]
    public LocalDate? ExpiryDate { get; internal set; }

    public Guid? SignatureId { get; internal set; }
}

/// <summary>Admin adds an attestation or rewrites one; a rewrite raises the version, so earlier signatures show as Due.</summary>
public class SaveAttestationTemplateModel : IValidatableObject, IModel
{
    public Guid? AttestationTemplateId { get; set; }

    [Required]
    [MaxLength(DbEntity.AttestationTemplate.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; }

    [Required]
    [MaxLength(DbEntity.AttestationTemplate.MaxLengthValues.Body)]
    [AutoTrim]
    public string Body { get; set; }

    public int? ValidityMonths { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Name the attestation.", [nameof(Name)]);
        if (string.IsNullOrWhiteSpace(Body) || Body.Trim().Length < 20)
            yield return new ValidationResult("Write the statement the clinician will sign.", [nameof(Body)]);
        if (ValidityMonths is < 1 or > 120)
            yield return new ValidationResult("Validity is between 1 and 120 months, or leave it blank.", [nameof(ValidityMonths)]);
    }
}

public class SignAttestationModel : IValidatableObject, IModel
{
    [Required]
    public Guid AttestationTemplateId { get; set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.TypedName)]
    [AutoTrim]
    public string TypedName { get; set; }

    [MaxLength(400_000)]
    public string? DrawnSignaturePng { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TypedName) || TypedName.Trim().Length < 2)
            yield return new ValidationResult("Type your full name to sign.", [nameof(TypedName)]);
    }
}

public class RequestAttestationModel : IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    public Guid AttestationTemplateId { get; set; }
}
