using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

/// <summary>One row of a credential's verification history.</summary>
[ReadOnly(true)]
public class VerificationModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid VerificationId { get; internal set; }

    [Required]
    public Guid CredentialId { get; internal set; }

    [Required]
    [EnumDataType(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants Source { get; internal set; }

    [Required]
    [EnumDataType(typeof(VerificationStatusConstants))]
    public VerificationStatusConstants Status { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime CheckedTimestamp { get; internal set; }

    /// <summary>Null when the check was automated.</summary>
    public Guid? CheckedByUserId { get; internal set; }

    public Guid? EvidenceDocumentId { get; internal set; }

    [MaxLength(4000)]
    public string? Notes { get; internal set; }
}
