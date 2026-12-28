using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Models;

/// <summary>One value a reader found and how sure it is (0 to 1). Under about 0.9 the screen asks the person to check it.</summary>
public class ExtractionFieldModel
{
    [Required]
    [MaxLength(200)]
    public string Value { get; set; }

    [Required]
    [Range(0, 1)]
    public double Confidence { get; set; }
}

/// <summary>What was read from an uploaded document. Suggestions only: accepting writes an Unverified credential.</summary>
[ReadOnly(true)]
public class ExtractionModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid CredentialDocumentId { get; internal set; }

    [Required]
    [EnumDataType(typeof(ExtractionStatusConstants))]
    public ExtractionStatusConstants Status { get; internal set; }

    [Required]
    [MaxLength(DbEntity.DocumentExtraction.MaxLengthValues.Extractor)]
    public string Extractor { get; internal set; }

    [MaxLength(DbEntity.DocumentExtraction.MaxLengthValues.Error)]
    public string? Error { get; internal set; }

    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants? Type { get; internal set; }

    public ExtractionFieldModel? SubType { get; internal set; }

    public ExtractionFieldModel? Number { get; internal set; }

    public ExtractionFieldModel? IssuingState { get; internal set; }

    public ExtractionFieldModel? IssuingBody { get; internal set; }

    public ExtractionFieldModel? IssueDate { get; internal set; }

    public ExtractionFieldModel? ExpiryDate { get; internal set; }

    public ExtractionFieldModel? HolderName { get; internal set; }

    /// <summary>The credential the accepted values were written to.</summary>
    public Guid? CredentialId { get; internal set; }
}

/// <summary>The values a person confirmed (possibly after correcting them). They become a credential, Unverified, attached to the document.</summary>
public class AcceptExtractionModel : IValidatableObject, IModel
{
    [Required]
    public Guid CredentialDocumentId { get; set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.SubType)]
    [AutoTrim]
    public string? SubType { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingBody)]
    [AutoTrim]
    public string? IssuingBody { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    [AutoTrim]
    public string? IssuingState { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    [AutoTrim]
    public string? Number { get; set; }

    [LocalDateRange]
    public LocalDate? IssueDate { get; set; }

    [LocalDateRange]
    public LocalDate? ExpiryDate { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        => CredentialWriteRules.Validate(Type, IssuingState, IssueDate, ExpiryDate);
}
