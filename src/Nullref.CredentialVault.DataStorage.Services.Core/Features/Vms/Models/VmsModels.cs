using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Models;

public class VmsHistoryModel
{
    [Required]
    [EnumDataType(typeof(VmsStatusConstants))]
    public VmsStatusConstants Status { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime At { get; internal set; }

    [MaxLength(DbEntity.VmsSubmission.MaxLengthValues.Note)]
    public string? Note { get; internal set; }
}

/// <summary>A packet sent to a facility's vendor management system for one assignment, with every status it has reported.</summary>
[ReadOnly(true)]
public class VmsSubmissionModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid VmsSubmissionId { get; internal set; }

    [Required]
    public Guid AssignmentId { get; internal set; }

    [Required]
    [EnumDataType(typeof(VmsStatusConstants))]
    public VmsStatusConstants Status { get; internal set; }

    [MaxLength(DbEntity.VmsSubmission.MaxLengthValues.FacilityCode)]
    public string? FacilityCode { get; internal set; }

    [MaxLength(DbEntity.VmsSubmission.MaxLengthValues.Reference)]
    public string? Reference { get; internal set; }

    [MaxLength(DbEntity.VmsSubmission.MaxLengthValues.Note)]
    public string? Note { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime SubmittedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastCheckedTimestamp { get; internal set; }

    public List<VmsHistoryModel>? History { get; internal set; }
}

public class SubmitVmsModel : IValidatableObject, IModel
{
    [Required]
    public Guid AssignmentId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
