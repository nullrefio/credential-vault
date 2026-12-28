using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

public class VerificationQueueQueryModel : PagingCriteriaModel, IValidatableObject
{
    public List<CredentialTypeConstants>? TypeFilter { get; set; }

    /// <summary>Defaults to everything that needs attention: Unverified, Expiring, Expired and Flagged.</summary>
    public List<CredentialStatusConstants>? StatusFilter { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
