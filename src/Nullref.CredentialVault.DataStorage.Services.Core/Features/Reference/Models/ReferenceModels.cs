using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Models;

/// <summary>A reference request as staff and the clinician see it. Never carries the token.</summary>
[ReadOnly(true)]
public class ReferenceRequestModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.ReferenceRequest.Id))]
    public Guid ReferenceRequestId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    public Guid? CredentialId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ReferenceRequest.MaxLengthValues.RefereeName)]
    public string RefereeName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ReferenceRequest.MaxLengthValues.RefereeEmail)]
    public string RefereeEmail { get; internal set; }

    /// <summary>Requested, Received, Verified, Declined or Expired. Expired is worked out on read when the link has lapsed unanswered.</summary>
    [Required]
    [EnumDataType(typeof(ReferenceStatusConstants))]
    public ReferenceStatusConstants Status { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime RequestedTimestamp { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? RespondedTimestamp { get; internal set; }
    public Guid? VerifiedByUserId { get; internal set; }

    /// <summary>Present once the referee has answered. Staff and the clinician it is about can read it.</summary>
    public ReferenceResponseModel? Response { get; internal set; }
}

[ReadOnly(true)]
public class ReferenceResponseModel : AbstractValidatableModel, IModel
{
    [MaxLength(DbEntity.ReferenceResponses.MaxLengthValues.Relationship)]
    public string? Relationship { get; internal set; }

    [MaxLength(DbEntity.ReferenceResponses.MaxLengthValues.HowLong)]
    public string? HowLong { get; internal set; }

    [Range(1, 5)]
    public int? Rating { get; internal set; }

    public bool? WouldRecommend { get; internal set; }
    [MaxLength(SubmitReferenceModel.Limits.Comments)]
    public string? Comments { get; internal set; }
}

public class CreateReferenceRequestModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    public Guid? CredentialId { get; set; }

    [Required]
    [MaxLength(DbEntity.ReferenceRequest.MaxLengthValues.RefereeName)]
    [AutoTrim]
    public string RefereeName { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.ReferenceRequest.MaxLengthValues.RefereeEmail)]
    [AutoTrim]
    public string RefereeEmail { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>What the referee sees before answering: enough to know what they are being asked, nothing more.</summary>
[ReadOnly(true)]
public class ReferenceFormModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.ReferenceRequest.MaxLengthValues.RefereeName)]
    public string RefereeName { get; internal set; }

    /// <summary>The clinician's name and profession only. No contact details, NPI or credentials.</summary>
    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName + DbEntity.Clinician.MaxLengthValues.LastName + 1)]
    public string ClinicianName { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Profession)]
    public string? Profession { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }
}

/// <summary>A referee's answers, submitted with the link's token. No login.</summary>
public class SubmitReferenceModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(200)]
    public string Token { get; set; }

    /// <summary>True to decline to give a reference; the other answers are then ignored.</summary>
    [Required]
    public bool Declined { get; set; }

    [MaxLength(DbEntity.ReferenceResponses.MaxLengthValues.Relationship)]
    [AutoTrim]
    public string? Relationship { get; set; }

    [MaxLength(DbEntity.ReferenceResponses.MaxLengthValues.HowLong)]
    [AutoTrim]
    public string? HowLong { get; set; }

    [Range(1, 5)]
    public int? Rating { get; set; }

    public bool? WouldRecommend { get; set; }

    [MaxLength(Limits.Comments)]
    [AutoTrim]
    public string? Comments { get; set; }

    public static class Limits
    {
        public const int Comments = 4000;
    }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Declined) yield break;

        if (string.IsNullOrWhiteSpace(Relationship))
            yield return new ValidationResult("Say how you know this person.", [nameof(Relationship)]);
        if (Rating is null)
            yield return new ValidationResult("Give a rating from 1 to 5.", [nameof(Rating)]);
    }
}
