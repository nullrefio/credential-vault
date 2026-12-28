using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Models;

/// <summary>A kind of health or screening item and how long it stays valid.</summary>
[ReadOnly(true)]
public class HealthItemTypeModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.HealthItemType.Id))]
    public Guid HealthItemTypeId { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; internal set; }

    [Required]
    [MaxLength(DbEntity.HealthItemType.MaxLengthValues.SubType)]
    public string SubType { get; internal set; }

    [Required]
    [EnumDataType(typeof(HealthValidityKindConstants))]
    public HealthValidityKindConstants ValidityKind { get; internal set; }

    public int? ValidityAmount { get; internal set; }
    public int? SeasonEndMonth { get; internal set; }
    public int? SeasonEndDay { get; internal set; }

    [Required]
    public bool AllowsDeclination { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }
}

public class SaveHealthItemTypeModel : IValidatableObject, IModel
{
    /// <summary>Set to change an existing type; empty to add one.</summary>
    public Guid? HealthItemTypeId { get; set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; }

    [Required]
    [MaxLength(DbEntity.HealthItemType.MaxLengthValues.SubType)]
    [AutoTrim]
    public string SubType { get; set; }

    [Required]
    [EnumDataType(typeof(HealthValidityKindConstants))]
    public HealthValidityKindConstants ValidityKind { get; set; }

    [Range(1, 1200)]
    public int? ValidityAmount { get; set; }

    [Range(1, 12)]
    public int? SeasonEndMonth { get; set; }

    [Range(1, 31)]
    public int? SeasonEndDay { get; set; }

    [Required]
    public bool AllowsDeclination { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!Utilities.HealthRules.IsHealthType(CredentialType))
            yield return new ValidationResult("Choose a health or screening type.", [nameof(CredentialType)]);

        if (string.IsNullOrWhiteSpace(SubType))
            yield return new ValidationResult("Name the item.", [nameof(SubType)]);

        if (ValidityKind is HealthValidityKindConstants.Months or HealthValidityKindConstants.Days && ValidityAmount is null)
            yield return new ValidationResult("Say for how long it is valid.", [nameof(ValidityAmount)]);

        if (ValidityKind == HealthValidityKindConstants.SeasonEnd && (SeasonEndMonth is null || SeasonEndDay is null))
            yield return new ValidationResult("Give the month and day the season ends.", [nameof(SeasonEndMonth)]);

        if (ValidityKind == HealthValidityKindConstants.Unknown || !Enum.IsDefined(ValidityKind))
            yield return new ValidationResult("Choose how long it is valid.", [nameof(ValidityKind)]);

        if (AllowsDeclination && CredentialType != CredentialTypeConstants.Immunization)
            yield return new ValidationResult("Only an immunization can be declined.", [nameof(AllowsDeclination)]);
    }
}
