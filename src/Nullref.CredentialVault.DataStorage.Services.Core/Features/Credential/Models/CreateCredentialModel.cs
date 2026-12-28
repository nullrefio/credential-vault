using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;

/// <summary>
/// Request body for adding a credential. There is deliberately no status: verification is something the
/// platform does to a credential, not something its holder asserts, so a new row is always Unverified.
/// </summary>
public class CreateCredentialModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.SubType)]
    [AutoTrim]
    public string? SubType { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingBody)]
    [AutoTrim]
    public string? IssuingBody { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    [AutoTrim]
    public string? IssuingState { get; set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    [AutoTrim]
    public string? Number { get; set; }

    /// <summary>The outcome of a health or screening item (immunization, TB test, drug screen, background check, fit test, physical).</summary>
    [EnumDataType(typeof(HealthResultConstants))]
    public HealthResultConstants? Result { get; set; }

    /// <summary>The day it was done. When no expiry is typed, the item type's validity rule works one out from this.</summary>
    [LocalDateRange]
    public LocalDate? ResultDate { get; set; }

    /// <summary>A Nurse Licensure Compact (multistate) license. Allowed only on an RN or LPN license from an implemented compact state.</summary>
    [Required]
    public bool IsMultistate { get; set; }

    [LocalDateRange]
    public LocalDate? IssueDate { get; set; }

    [LocalDateRange]
    public LocalDate? ExpiryDate { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        => CredentialWriteRules.Validate(Type, IssuingState, IssueDate, ExpiryDate);
}

/// <summary>The rules the create and update models share, written once so they cannot drift.</summary>
internal static class CredentialWriteRules
{
    public static IEnumerable<ValidationResult> Validate(CredentialTypeConstants type, string? issuingState, LocalDate? issueDate, LocalDate? expiryDate)
    {
        if (type == CredentialTypeConstants.Unknown || !Enum.IsDefined(type))
            yield return new ValidationResult("Choose a credential type.", ["Type"]);

        if (type == CredentialTypeConstants.StateLicense && string.IsNullOrWhiteSpace(issuingState))
            yield return new ValidationResult("A state license needs the issuing state.", ["IssuingState"]);

        if (!string.IsNullOrWhiteSpace(issuingState) && issuingState.Trim().Length != 2)
            yield return new ValidationResult("Use the two-letter state code.", ["IssuingState"]);

        if (issueDate is not null && expiryDate is not null && expiryDate < issueDate)
            yield return new ValidationResult("A credential cannot expire before it was issued.", ["ExpiryDate"]);
    }
}
