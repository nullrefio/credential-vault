using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models;

/// <summary>
/// A person's exclusion check for a clinician NpiData could not match (no NPI, or an NPI NPPES does not know). Nothing ever
/// auto-confirms a name-only match, so this is how those clinicians get a recorded result.
/// </summary>
public class RecordManualExclusionModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    [MaxLength(DbEntity.ExclusionCheck.MaxLengthValues.ListName)]
    [AutoTrim]
    public string ListName { get; set; }

    [Required]
    [EnumDataType(typeof(ExclusionOutcomeConstants))]
    public ExclusionOutcomeConstants Outcome { get; set; }

    [Required]
    public Guid EvidenceDocumentId { get; set; }

    [MaxLength(DbEntity.ExclusionCheck.MaxLengthValues.Detail)]
    [AutoTrim]
    public string? Detail { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Outcome is not (ExclusionOutcomeConstants.Clear or ExclusionOutcomeConstants.Listed))
            yield return new ValidationResult("Record Clear or Listed.", [nameof(Outcome)]);
    }
}
