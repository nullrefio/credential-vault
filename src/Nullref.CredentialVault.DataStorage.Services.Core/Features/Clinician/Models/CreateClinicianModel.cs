using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;

/// <summary>
/// Request body for adding a clinician. When <see cref="Npi"/> is given, a blank name or profession is filled
/// from NpiData (best effort; an NpiData outage never blocks creation if the name was supplied).
/// </summary>
public class CreateClinicianModel : IValidatableObject, IModel
{
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    [AutoTrim]
    public string? Npi { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    [AutoTrim]
    public string? FirstName { get; set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    [AutoTrim]
    public string? LastName { get; set; }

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

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Npi) && !NpiNumber.IsValid(Npi.Trim()))
            yield return new ValidationResult("That is not a valid NPI.", [nameof(Npi)]);

        if (string.IsNullOrWhiteSpace(Npi))
        {
            if (string.IsNullOrWhiteSpace(FirstName))
                yield return new ValidationResult("A first name is required when there is no NPI.", [nameof(FirstName)]);
            if (string.IsNullOrWhiteSpace(LastName))
                yield return new ValidationResult("A last name is required when there is no NPI.", [nameof(LastName)]);
        }
    }
}
