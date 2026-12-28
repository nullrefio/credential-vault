using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Models;

/// <summary>One line of a requirement set as staff see it.</summary>
[ReadOnly(true)]
public class RequirementItemModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid RequirementItemId { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; internal set; }

    [MaxLength(DbEntity.RequirementItem.MaxLengthValues.SubType)]
    public string? SubType { get; internal set; }

    [Required]
    public bool MustBeVerified { get; internal set; }

    [Required]
    public bool MustBeValidThroughAssignmentEnd { get; internal set; }

    [Required]
    public bool AcceptsCompactLicense { get; internal set; }

    [Required]
    public bool AcceptsDeclination { get; internal set; }

    [Required]
    public bool IsOptional { get; internal set; }

    [MaxLength(DbEntity.RequirementItem.MaxLengthValues.Notes)]
    public string? Notes { get; internal set; }

    [Required]
    public int SortOrder { get; internal set; }
}

/// <summary>A requirement set with its items. A set with no facility is in the agency library.</summary>
[ReadOnly(true)]
public class RequirementSetModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.RequirementSet.Id))]
    public Guid RequirementSetId { get; internal set; }

    public Guid? FacilityId { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string? FacilityName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Name)]
    [Sortable(MappedField = nameof(DbEntity.RequirementSet.Name))]
    public string Name { get; internal set; }

    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Profession)]
    public string? Profession { get; internal set; }

    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Unit)]
    public string? Unit { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    [Required]
    public bool IsLibrary { get; internal set; }

    public List<RequirementItemModel> Items { get; internal set; } = [];
}

public class RequirementSetQueryModel : PagingCriteriaModel, IValidatableObject
{
    /// <summary>Only this facility's sets.</summary>
    public Guid? FacilityId { get; set; }

    /// <summary>True for the agency library only; false for facility sets only; null for both.</summary>
    public bool? LibraryFilter { get; set; }

    public bool? IsActiveFilter { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>A line of a requirement set being written. Leave <see cref="RequirementItemId"/> empty for a new line.</summary>
public class RequirementItemInputModel : IValidatableObject, IModel
{
    public Guid? RequirementItemId { get; set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; }

    [MaxLength(DbEntity.RequirementItem.MaxLengthValues.SubType)]
    [AutoTrim]
    public string? SubType { get; set; }

    [Required]
    public bool MustBeVerified { get; set; } = true;

    [Required]
    public bool MustBeValidThroughAssignmentEnd { get; set; } = true;

    [Required]
    public bool AcceptsCompactLicense { get; set; }

    /// <summary>A clinician's declination with an exemption (influenza, COVID-19) meets this line.</summary>
    [Required]
    public bool AcceptsDeclination { get; set; }

    [Required]
    public bool IsOptional { get; set; }

    [MaxLength(DbEntity.RequirementItem.MaxLengthValues.Notes)]
    [AutoTrim]
    public string? Notes { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (CredentialType == CredentialTypeConstants.Unknown)
            yield return new ValidationResult("Choose the kind of credential.", [nameof(CredentialType)]);

        if (AcceptsCompactLicense && CredentialType != CredentialTypeConstants.StateLicense)
            yield return new ValidationResult("Only a state license can accept a compact license.", [nameof(AcceptsCompactLicense)]);

        if (AcceptsDeclination && CredentialType != CredentialTypeConstants.Immunization)
            yield return new ValidationResult("Only an immunization can accept a declination.", [nameof(AcceptsDeclination)]);
    }
}

public class CreateRequirementSetModel : IValidatableObject, IModel
{
    public const int MaxItems = 60;

    /// <summary>Null creates a set in the agency library.</summary>
    public Guid? FacilityId { get; set; }

    [Required]
    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; }

    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Profession)]
    [AutoTrim]
    public string? Profession { get; set; }

    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Unit)]
    [AutoTrim]
    public string? Unit { get; set; }

    /// <summary>Start from another set: its profession, unit and items are copied, and any items given here are added after them.</summary>
    public Guid? CopyFromRequirementSetId { get; set; }

    public List<RequirementItemInputModel> Items { get; set; } = [];

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Enter a name for the set.", [nameof(Name)]);

        foreach (var error in RequirementSetRules.CheckItems(Items, nameof(Items)))
            yield return error;
    }
}

public class UpdateRequirementSetModel : IValidatableObject, IModel
{
    [Required]
    public Guid RequirementSetId { get; set; }

    [Required]
    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; }

    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Profession)]
    [AutoTrim]
    public string? Profession { get; set; }

    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Unit)]
    [AutoTrim]
    public string? Unit { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    /// <summary>The complete list of lines. A line left out is removed; a line without an id is added.</summary>
    public List<RequirementItemInputModel> Items { get; set; } = [];

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Enter a name for the set.", [nameof(Name)]);

        foreach (var error in RequirementSetRules.CheckItems(Items, nameof(Items)))
            yield return error;
    }
}

internal static class RequirementSetRules
{
    public static IEnumerable<ValidationResult> CheckItems(List<RequirementItemInputModel>? items, string field)
    {
        if (items is null) yield break;

        if (items.Count > CreateRequirementSetModel.MaxItems)
            yield return new ValidationResult($"A set holds at most {CreateRequirementSetModel.MaxItems} lines.", [field]);

        var seen = new HashSet<(CredentialTypeConstants, string)>();
        foreach (var item in items)
        {
            var key = (item.CredentialType, (item.SubType ?? string.Empty).Trim().ToUpperInvariant());
            if (!seen.Add(key))
            {
                yield return new ValidationResult("Each kind of credential can be listed once. Use a sub-type to ask for several of one kind.", [field]);
                yield break;
            }
        }
    }
}
