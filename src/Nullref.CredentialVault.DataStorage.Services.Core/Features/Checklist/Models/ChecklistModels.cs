using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Models;

public class ChecklistItemModel
{
    [Required]
    [MaxLength(40)]
    public string Key { get; set; }

    [Required]
    [MaxLength(300)]
    public string Text { get; set; }
}

public class ChecklistSectionModel
{
    [Required]
    [MaxLength(150)]
    public string Title { get; set; }

    [Required]
    public List<ChecklistItemModel> Items { get; set; } = [];
}

/// <summary>A skills checklist: sections of skills a clinician rates themselves on from 1 to 4.</summary>
[ReadOnly(true)]
public class ChecklistTemplateModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.ChecklistTemplate.Id))]
    public Guid ChecklistTemplateId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ChecklistTemplate.MaxLengthValues.Name)]
    public string Name { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ChecklistTemplate.MaxLengthValues.Profession)]
    public string Profession { get; internal set; }

    [MaxLength(DbEntity.ChecklistTemplate.MaxLengthValues.Specialty)]
    public string? Specialty { get; internal set; }

    [Required]
    public int Version { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    [Required]
    public int ItemCount { get; internal set; }

    [Required]
    public List<ChecklistSectionModel> Sections { get; internal set; } = [];
}

/// <summary>Changes a checklist by writing its next version; the old version stays as it was, so existing assignments keep the questions they were given.</summary>
public class SaveChecklistTemplateModel : IValidatableObject, IModel
{
    /// <summary>The template being changed. Empty adds a new checklist.</summary>
    public Guid? ChecklistTemplateId { get; set; }

    [Required]
    [MaxLength(50)]
    [AutoTrim]
    public string Name { get; set; }

    [Required]
    [MaxLength(DbEntity.ChecklistTemplate.MaxLengthValues.Profession)]
    [AutoTrim]
    public string Profession { get; set; }

    [MaxLength(DbEntity.ChecklistTemplate.MaxLengthValues.Specialty)]
    [AutoTrim]
    public string? Specialty { get; set; }

    [Required]
    public List<ChecklistSectionModel> Sections { get; set; } = [];

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Name the checklist.", [nameof(Name)]);
        if (string.IsNullOrWhiteSpace(Profession))
            yield return new ValidationResult("Say which profession it is for.", [nameof(Profession)]);
        if (Sections.Count == 0 || Sections.Any(s => s.Items.Count == 0))
            yield return new ValidationResult("Every section needs at least one skill.", [nameof(Sections)]);
        if (Sections.Any(s => string.IsNullOrWhiteSpace(s.Title)) || Sections.SelectMany(s => s.Items).Any(i => string.IsNullOrWhiteSpace(i.Text) || string.IsNullOrWhiteSpace(i.Key)))
            yield return new ValidationResult("Every section and skill needs text.", [nameof(Sections)]);
        var keys = Sections.SelectMany(s => s.Items).Select(i => i.Key).ToList();
        if (keys.Count != keys.Distinct().Count())
            yield return new ValidationResult("Each skill needs its own key.", [nameof(Sections)]);
    }
}

public class ChecklistAnswerModel
{
    [Required]
    [MaxLength(40)]
    public string ItemKey { get; set; }

    /// <summary>1 (no experience) to 4 (proficient).</summary>
    [Required]
    [Range(1, 4)]
    public int Rating { get; set; }

    /// <summary>How often they do it, in their words (for example "weekly").</summary>
    [MaxLength(40)]
    public string? Frequency { get; set; }
}

/// <summary>A checklist sent to a clinician. The list form leaves out the sections and answers; one assignment includes them.</summary>
[ReadOnly(true)]
public class ChecklistAssignmentModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.ChecklistAssignment.Id))]
    public Guid ChecklistAssignmentId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ChecklistTemplate.MaxLengthValues.Name)]
    public string TemplateName { get; internal set; }

    [Required]
    public int TemplateVersion { get; internal set; }

    [Required]
    [EnumDataType(typeof(ChecklistStatusConstants))]
    public ChecklistStatusConstants Status { get; internal set; }

    [Required]
    public int ItemCount { get; internal set; }

    [Required]
    public int AnsweredCount { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime AssignedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? SubmittedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? ReviewedTimestamp { get; internal set; }

    [MaxLength(DbEntity.ChecklistAssignment.MaxLengthValues.ReviewNote)]
    public string? ReviewNote { get; internal set; }

    public Guid? CredentialId { get; internal set; }

    public Guid? SignatureId { get; internal set; }

    /// <summary>Only on a single assignment.</summary>
    public List<ChecklistSectionModel>? Sections { get; internal set; }

    /// <summary>Only on a single assignment.</summary>
    public List<ChecklistAnswerModel>? Answers { get; internal set; }
}

public class AssignChecklistModel : IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    public Guid ChecklistTemplateId { get; set; }
}

public class SaveChecklistAnswersModel : IValidatableObject, IModel
{
    [Required]
    public Guid ChecklistAssignmentId { get; set; }

    [Required]
    public List<ChecklistAnswerModel> Answers { get; set; } = [];

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Answers.Any(a => a.Rating is < 1 or > 4))
            yield return new ValidationResult("Rate each skill from 1 to 4.", [nameof(Answers)]);
    }
}

/// <summary>The clinician signs and submits the checklist they have filled in.</summary>
public class SubmitChecklistModel : IValidatableObject, IModel
{
    [Required]
    public Guid ChecklistAssignmentId { get; set; }

    [Required]
    [MaxLength(DbEntity.Signature.MaxLengthValues.TypedName)]
    [AutoTrim]
    public string TypedName { get; set; }

    [MaxLength(400_000)]
    public string? DrawnSignaturePng { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TypedName) || TypedName.Trim().Length < 2)
            yield return new ValidationResult("Type your full name to sign.", [nameof(TypedName)]);
    }
}

public class ReviewChecklistModel : IValidatableObject, IModel
{
    [Required]
    public Guid ChecklistAssignmentId { get; set; }

    /// <summary>True accepts it and puts a Skills checklist on file; false sends it back to the clinician with the note.</summary>
    [Required]
    public bool Accepted { get; set; }

    [MaxLength(DbEntity.ChecklistAssignment.MaxLengthValues.ReviewNote)]
    [AutoTrim]
    public string? Note { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!Accepted && string.IsNullOrWhiteSpace(Note))
            yield return new ValidationResult("Say what the clinician needs to change.", [nameof(Note)]);
    }
}
