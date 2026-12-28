using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

/// <summary>
/// A person's result after looking a credential up at its issuer. A <c>Verified</c> result needs evidence, because
/// "I checked it" is only worth something to the next reader if they can see what was checked.
/// </summary>
public class RecordVerificationModel : IValidatableObject, IModel
{
    [Required]
    public Guid CredentialId { get; set; }

    [Required]
    [EnumDataType(typeof(VerificationStatusConstants))]
    public VerificationStatusConstants Status { get; set; }

    /// <summary>A screenshot or PDF already uploaded for this clinician.</summary>
    public Guid? EvidenceDocumentId { get; set; }

    [MaxLength(2000)]
    [AutoTrim]
    public string? Notes { get; set; }

    /// <summary>The expiry date the issuer shows, when it differs from what is on file.</summary>
    [LocalDateRange]
    public LocalDate? ObservedExpiryDate { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Status is VerificationStatusConstants.Unknown or VerificationStatusConstants.Pending || !Enum.IsDefined(Status))
            yield return new ValidationResult("Record Verified, Failed, Discrepancy or Not found.", [nameof(Status)]);

        if (Status == VerificationStatusConstants.Verified && EvidenceDocumentId is null)
            yield return new ValidationResult("Attach the screenshot or PDF you checked.", [nameof(EvidenceDocumentId)]);

        if (Status is VerificationStatusConstants.Failed or VerificationStatusConstants.Discrepancy or VerificationStatusConstants.NotFoundInSource
            && string.IsNullOrWhiteSpace(Notes))
            yield return new ValidationResult("Say what you found.", [nameof(Notes)]);
    }
}
