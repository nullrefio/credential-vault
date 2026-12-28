using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Models;

public class AlertQueryModel : PagingCriteriaModel, IValidatableObject
{
    /// <summary>Defaults to open alerts only. Send true to see acknowledged ones as well.</summary>
    public bool IncludeAcknowledged { get; set; }

    public List<AlertTypeConstants>? TypeFilter { get; set; }

    public Guid? ClinicianId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
