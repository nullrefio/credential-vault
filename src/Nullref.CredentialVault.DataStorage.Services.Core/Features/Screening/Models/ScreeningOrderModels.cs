using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Models;

/// <summary>A background check or drug screen ordered for a clinician. The outcome is empty for a seat that may not see health results.</summary>
[ReadOnly(true)]
public class ScreeningOrderModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.ScreeningOrder.Id))]
    public Guid ScreeningOrderId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [EnumDataType(typeof(ScreeningKindConstants))]
    public ScreeningKindConstants Kind { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ScreeningOrder.MaxLengthValues.Vendor)]
    public string Vendor { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ScreeningOrder.MaxLengthValues.Package)]
    public string Package { get; internal set; }

    [Required]
    [EnumDataType(typeof(ScreeningStatusConstants))]
    public ScreeningStatusConstants Status { get; internal set; }

    /// <summary>Clear, Consider, Negative or Adverse once complete. Null while open, or when the caller may not see results.</summary>
    [EnumDataType(typeof(HealthResultConstants))]
    public HealthResultConstants? Outcome { get; internal set; }

    [MaxLength(DbEntity.ScreeningOrder.MaxLengthValues.Note)]
    public string? Note { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public NodaTime.LocalDateTime OrderedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public NodaTime.LocalDateTime? CompletedTimestamp { get; internal set; }

    public Guid? CredentialId { get; internal set; }
}

public class CreateScreeningOrderModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    [EnumDataType(typeof(ScreeningKindConstants))]
    public ScreeningKindConstants Kind { get; set; }

    /// <summary>The vendor package. Empty uses the agency's default for the kind.</summary>
    [MaxLength(DbEntity.ScreeningOrder.MaxLengthValues.Package)]
    [AutoTrim]
    public string? Package { get; set; }

    /// <summary>
    /// For a background check when the clinician has not signed the disclosure in the app: staff confirm a signed paper disclosure and authorization is on file.
    /// Not needed when the clinician signed it in the app (the order then points at that signature).
    /// </summary>
    [Required]
    public bool AuthorizationOnFile { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Kind is not (ScreeningKindConstants.BackgroundCheck or ScreeningKindConstants.DrugScreen))
            yield return new ValidationResult("Choose a background check or a drug screen.", [nameof(Kind)]);
    }
}
