using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models;

[ReadOnly(true)]
public class ExclusionCheckModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ExclusionCheckId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ExclusionCheck.MaxLengthValues.ListName)]
    public string ListName { get; internal set; }

    [Required]
    [EnumDataType(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants Source { get; internal set; }

    [Required]
    [EnumDataType(typeof(ExclusionOutcomeConstants))]
    public ExclusionOutcomeConstants Outcome { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime CheckedTimestamp { get; internal set; }

    public Guid? CheckedByUserId { get; internal set; }
    public Guid? EvidenceDocumentId { get; internal set; }

    [MaxLength(DbEntity.ExclusionCheck.MaxLengthValues.Detail)]
    public string? Detail { get; internal set; }
}

/// <summary>What a run of the exclusion checks produced.</summary>
[ReadOnly(true)]
public class ExclusionRunResultModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    /// <summary>True when NpiData could not be reached. Nothing was written, and nothing may be read as "clear".</summary>
    [Required]
    public bool Unavailable { get; internal set; }

    [Required]
    public bool AnyListed { get; internal set; }

    [Required]
    public bool NeedsManualReview { get; internal set; }

    public List<ExclusionCheckModel> Checks { get; internal set; } = [];
}
