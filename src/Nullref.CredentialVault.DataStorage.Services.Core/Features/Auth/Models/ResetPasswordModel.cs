namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;

/// <summary>Request body for redeeming a reset token. The email travels with the token as a second check.</summary>
public class ResetPasswordModel : IValidatableObject, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; }

    [Required]
    [MaxLength(DbEntity.PasswordResetToken.MaxLengthValues.TokenHash)]
    [AutoTrim]
    public string Token { get; set; }

    [Required]
    [MaxLength(PasswordPolicy.MaximumLength)]
    public string NewPassword { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (PasswordPolicy.Validate(NewPassword) is { } failure)
            yield return new ValidationResult(failure, [nameof(NewPassword)]);
    }
}
