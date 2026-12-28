using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;

public class CredentialListQueryModel : PagingCriteriaModel, IValidatableObject
{
    public Guid? ClinicianFilter { get; set; }
    public List<CredentialTypeConstants>? TypeFilter { get; set; }
    public List<CredentialStatusConstants>? StatusFilter { get; set; }

    /// <summary>Only credentials whose expiry date falls within this many days from today (already-expired included).</summary>
    [Range(0, 3650)]
    public int? ExpiringWithinDays { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
