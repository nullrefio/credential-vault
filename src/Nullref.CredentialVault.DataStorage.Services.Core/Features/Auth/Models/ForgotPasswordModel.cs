namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;

/// <summary>
/// Request body for starting a password reset. The response is the same whether or not the address is on
/// file; an endpoint that tells you which addresses are registered enumerates your users.
/// </summary>
public class ForgotPasswordModel : IValidatableObject, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
