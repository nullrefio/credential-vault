using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;

/// <summary>One requirement of an assignment and how it stands today. <see cref="Gap"/> is null when it is met.</summary>
[ReadOnly(true)]
public class AssignmentChecklistItemModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid RequirementItemId { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; internal set; }

    [MaxLength(DbEntity.RequirementItem.MaxLengthValues.SubType)]
    public string? SubType { get; internal set; }

    /// <summary>The requirement in words, for example "Life-support certificate (ACLS)".</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; internal set; }

    [Required]
    public bool IsOptional { get; internal set; }

    [Required]
    public bool MustBeVerified { get; internal set; }

    [Required]
    public bool MustBeValidThroughAssignmentEnd { get; internal set; }

    [MaxLength(DbEntity.RequirementItem.MaxLengthValues.Notes)]
    public string? Notes { get; internal set; }

    /// <summary>"Multistate (compact) license from TX" when the line is met by a compact license from another state.</summary>
    [MaxLength(100)]
    public string? MatchNote { get; internal set; }

    [EnumDataType(typeof(GapKindConstants))]
    public GapKindConstants? Gap { get; internal set; }

    /// <summary>The credential that best matches, if any.</summary>
    public Guid? CredentialId { get; internal set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    public string? CredentialNumber { get; internal set; }

    [EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants? CredentialStatus { get; internal set; }

    [LocalDateRange]
    public LocalDate? CredentialExpiryDate { get; internal set; }

    /// <summary>The words for the gap: what is wrong and, where it applies, when it lapses.</summary>
    [MaxLength(300)]
    public string? GapText { get; internal set; }
}

/// <summary>An assignment as staff (and the clinician) see it.</summary>
[ReadOnly(true)]
public class AssignmentModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Assignment.Id))]
    public Guid AssignmentId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    public string ClinicianFirstName { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Clinician.LastName), MappedEntity = nameof(DbEntity.Clinician))]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    public string ClinicianLastName { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Facility.Name), MappedEntity = nameof(DbEntity.Facility))]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.State)]
    public string FacilityState { get; internal set; }

    [Required]
    public Guid RequirementSetId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.RequirementSet.MaxLengthValues.Name)]
    public string RequirementSetName { get; internal set; }

    [MaxLength(DbEntity.Assignment.MaxLengthValues.Unit)]
    public string? Unit { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Assignment.StartDate))]
    [LocalDateRange]
    public LocalDate StartDate { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Assignment.EndDate))]
    [LocalDateRange]
    public LocalDate EndDate { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Assignment.Status))]
    [EnumDataType(typeof(AssignmentStatusConstants))]
    public AssignmentStatusConstants Status { get; internal set; }

    /// <summary>Null unless the caller may see rates (Insights).</summary>
    public decimal? BillRateHourly { get; internal set; }

    public decimal? HoursPerWeek { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? ClearedTimestamp { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Assignment.ReadinessStatus))]
    [EnumDataType(typeof(ReadinessStatusConstants))]
    public ReadinessStatusConstants ReadinessStatus { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ReadinessTimestamp { get; internal set; }

    /// <summary>Unmet, non-optional requirements as of the last recompute.</summary>
    [Required]
    public int GapCount { get; internal set; }

    /// <summary>The requirements with their current standing. Filled for one assignment, or in a list that asks for it.</summary>
    public List<AssignmentChecklistItemModel> Checklist { get; internal set; } = [];
}

public class AssignmentQueryModel : PagingCriteriaModel, IValidatableObject
{
    public Guid? ClinicianId { get; set; }

    public Guid? FacilityId { get; set; }

    public List<AssignmentStatusConstants>? StatusFilter { get; set; }

    public List<ReadinessStatusConstants>? ReadinessFilter { get; set; }

    /// <summary>Only assignments that start from today to this many days ahead (and have not started).</summary>
    [Range(0, 365)]
    public int? StartsWithinDays { get; set; }

    /// <summary>True to fill each row's checklist. Costs a credential lookup per clinician, so ask for it only when it is shown.</summary>
    public bool IncludeChecklist { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

public class CreateAssignmentModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    public Guid FacilityId { get; set; }

    /// <summary>The facility's own set, or a library set.</summary>
    [Required]
    public Guid RequirementSetId { get; set; }

    [MaxLength(DbEntity.Assignment.MaxLengthValues.Unit)]
    [AutoTrim]
    public string? Unit { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate StartDate { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate EndDate { get; set; }

    /// <summary>Taken only from a seat that may see rates; ignored from any other.</summary>
    [Range(0, 100000)]
    public decimal? BillRateHourly { get; set; }

    [Range(0, 168)]
    public decimal? HoursPerWeek { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("The assignment cannot end before it starts.", [nameof(EndDate)]);
    }
}

public class UpdateAssignmentModel : IValidatableObject, IModel
{
    [Required]
    public Guid AssignmentId { get; set; }

    [Required]
    public Guid RequirementSetId { get; set; }

    [MaxLength(DbEntity.Assignment.MaxLengthValues.Unit)]
    [AutoTrim]
    public string? Unit { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate StartDate { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate EndDate { get; set; }

    [Required]
    [EnumDataType(typeof(AssignmentStatusConstants))]
    public AssignmentStatusConstants Status { get; set; } = AssignmentStatusConstants.Pending;

    [Range(0, 100000)]
    public decimal? BillRateHourly { get; set; }

    [Range(0, 168)]
    public decimal? HoursPerWeek { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("The assignment cannot end before it starts.", [nameof(EndDate)]);

        if (Status == AssignmentStatusConstants.Unknown)
            yield return new ValidationResult("Choose a status.", [nameof(Status)]);
    }
}

/// <summary>Builds a packet from the credentials that meet the assignment's requirements.</summary>
public class BuildAssignmentPacketModel : IValidatableObject, IModel
{
    [Required]
    public Guid AssignmentId { get; set; }

    /// <summary>Days the link stays open. 1 to 90; 30 by default.</summary>
    [Range(1, 90)]
    [Required]
    public int ExpiresInDays { get; set; } = 30;

    [Required]
    public bool IncludeEvidence { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
