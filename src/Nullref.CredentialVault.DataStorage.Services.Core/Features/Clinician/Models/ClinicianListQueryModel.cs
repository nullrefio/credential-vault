using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;

/// <summary>List filters. Omitting all of them returns every non-deleted clinician.</summary>
public class ClinicianListQueryModel : PagingCriteriaModel, IValidatableObject
{
    public List<Guid>? BrandFilter { get; set; }

    /// <summary>Null means both active and disabled.</summary>
    public bool? IsActiveFilter { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
