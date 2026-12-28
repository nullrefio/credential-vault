using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;

/// <summary>
/// Request body for editing a credential. The type and owner cannot change. Changing the number, issuer or expiry
/// of a checked credential makes the old check stale, so the status is recomputed (and falls back to Unverified
/// until it is checked again).
/// </summary>
public class UpdateCredentialModel : IValidatableObject, IModel
{
    [Required]
    public Guid CredentialId { get; set; }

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
    {
        if (!string.IsNullOrWhiteSpace(IssuingState) && IssuingState.Trim().Length != 2)
            yield return new ValidationResult("Use the two-letter state code.", [nameof(IssuingState)]);

        if (IssueDate is not null && ExpiryDate is not null && ExpiryDate < IssueDate)
            yield return new ValidationResult("A credential cannot expire before it was issued.", [nameof(ExpiryDate)]);
    }
}
