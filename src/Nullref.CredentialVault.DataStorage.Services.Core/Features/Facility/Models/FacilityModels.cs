using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Models;

/// <summary>A site clinicians are placed at.</summary>
[ReadOnly(true)]
public class FacilityModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Facility.Id))]
    public Guid FacilityId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    [Sortable(MappedField = nameof(DbEntity.Facility.Name))]
    public string Name { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.City)]
    [Sortable(MappedField = nameof(DbEntity.Facility.City))]
    public string? City { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    [Sortable(MappedField = nameof(DbEntity.Facility.State))]
    public string State { get; internal set; }

    [Required]
    [EnumDataType(typeof(VmsKindConstants))]
    public VmsKindConstants VmsKind { get; internal set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.VmsFacilityCode)]
    public string? VmsFacilityCode { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    [Required]
    public int RequirementSetCount { get; internal set; }
}

/// <summary>List filters. Omitting them returns every facility.</summary>
public class FacilityQueryModel : PagingCriteriaModel, IValidatableObject
{
    /// <summary>Null means both active and inactive.</summary>
    public bool? IsActiveFilter { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

public class CreateFacilityModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.City)]
    [AutoTrim]
    public string? City { get; set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    [AutoTrim]
    public string State { get; set; }

    [Required]
    [EnumDataType(typeof(VmsKindConstants))]
    public VmsKindConstants VmsKind { get; set; } = VmsKindConstants.None;

    [MaxLength(DbEntity.Facility.MaxLengthValues.VmsFacilityCode)]
    [AutoTrim]
    public string? VmsFacilityCode { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        => FacilityRules.Check(Name, State, VmsKind);
}

public class UpdateFacilityModel : IValidatableObject, IModel
{
    [Required]
    public Guid FacilityId { get; set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    [AutoTrim]
    public string Name { get; set; }

    [MaxLength(DbEntity.Facility.MaxLengthValues.City)]
    [AutoTrim]
    public string? City { get; set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    [AutoTrim]
    public string State { get; set; }

    [Required]
    [EnumDataType(typeof(VmsKindConstants))]
    public VmsKindConstants VmsKind { get; set; } = VmsKindConstants.None;

    [MaxLength(DbEntity.Facility.MaxLengthValues.VmsFacilityCode)]
    [AutoTrim]
    public string? VmsFacilityCode { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        => FacilityRules.Check(Name, State, VmsKind);
}

internal static class FacilityRules
{
    public static IEnumerable<ValidationResult> Check(string? name, string? state, VmsKindConstants vms)
    {
        if (string.IsNullOrWhiteSpace(name))
            yield return new ValidationResult("Enter the facility's name.", [nameof(CreateFacilityModel.Name)]);

        if (string.IsNullOrWhiteSpace(state) || state.Trim().Length != 2 || !state.Trim().All(char.IsLetter))
            yield return new ValidationResult("Enter the two-letter state, for example TX.", [nameof(CreateFacilityModel.State)]);

        if (vms == VmsKindConstants.Unknown)
            yield return new ValidationResult("Choose how the facility takes packets.", [nameof(CreateFacilityModel.VmsKind)]);
    }
}
