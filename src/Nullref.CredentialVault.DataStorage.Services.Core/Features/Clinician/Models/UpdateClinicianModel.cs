using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;

/// <summary>Request body for editing a clinician. The NPI is changed here too; changing it re-runs the checks.</summary>
public class UpdateClinicianModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    [AutoTrim]
    public string? Npi { get; set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    [AutoTrim]
    public string FirstName { get; set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    [AutoTrim]
    public string LastName { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Profession)]
    [AutoTrim]
    public string? Profession { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    [AutoTrim]
    public string? Phone { get; set; }

    [Required]
    public Guid BrandId { get; set; }

    [Required]
    public bool IsActive { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Npi) && !NpiNumber.IsValid(Npi.Trim()))
            yield return new ValidationResult("That is not a valid NPI.", [nameof(Npi)]);
    }
}
