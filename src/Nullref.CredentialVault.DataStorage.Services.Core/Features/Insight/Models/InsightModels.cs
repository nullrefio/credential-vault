using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Models;

/// <summary>Which window and which brand an Insights read covers. The window ends today.</summary>
public class InsightQueryModel : IValidatableObject, IModel
{
    /// <summary>How many days back the window reaches (1 to 365). Defaults to 30.</summary>
    [Required]
    [Range(1, 365)]
    public int Days { get; set; } = 30;

    /// <summary>Only this brand. Empty means the whole agency.</summary>
    public Guid? BrandId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>One figure on the dashboard, with the previous window for comparison and where to find the rows behind it.</summary>
[ReadOnly(true)]
public class InsightMetricModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(100)]
    public string Key { get; internal set; }

    [Required]
    [MaxLength(100)]
    public string Label { get; internal set; }

    /// <summary>percent, days, hours, dollars, count or perWeek.</summary>
    [Required]
    [MaxLength(20)]
    public string Unit { get; internal set; }

    /// <summary>Null when there is no data to work it out from.</summary>
    public decimal? Value { get; internal set; }

    /// <summary>The same figure for the window before this one; null for point-in-time figures that have no earlier reading yet.</summary>
    public decimal? PreviousValue { get; internal set; }

    /// <summary>Which way is good: Up, Down or None.</summary>
    [Required]
    [MaxLength(10)]
    public string GoodDirection { get; internal set; }

    /// <summary>The screen that lists the rows behind the figure, as an app path.</summary>
    [MaxLength(200)]
    public string? LinkPath { get; internal set; }
}

[ReadOnly(true)]
public class InsightSourceCountModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(100)]
    public string Source { get; internal set; }

    [Required]
    public int Count { get; internal set; }
}

[ReadOnly(true)]
public class InsightBrandReadinessModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid BrandId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Brand.MaxLengthValues.Name)]
    public string BrandName { get; internal set; }

    [Required]
    public int Ready { get; internal set; }

    [Required]
    public int Total { get; internal set; }
}

[ReadOnly(true)]
public class InsightWeekModel : AbstractValidatableModel, IModel
{
    [Required]
    [LocalDateRange]
    public LocalDate WeekStart { get; internal set; }

    public decimal? MedianDays { get; internal set; }

    [Required]
    public int Count { get; internal set; }
}

[ReadOnly(true)]
public class InsightSummaryModel : AbstractValidatableModel, IModel
{
    [Required]
    public int Days { get; internal set; }

    [Required]
    [LocalDateRange]
    public LocalDate From { get; internal set; }

    [Required]
    [LocalDateRange]
    public LocalDate To { get; internal set; }

    public Guid? BrandId { get; internal set; }

    public List<InsightMetricModel> Metrics { get; internal set; } = [];

    /// <summary>Verifications in the window by where they came from.</summary>
    public List<InsightSourceCountModel> Sources { get; internal set; } = [];

    /// <summary>Readiness by brand. Always across all brands, so the bar chart can compare them.</summary>
    public List<InsightBrandReadinessModel> ReadinessByBrand { get; internal set; } = [];

    /// <summary>Median days to clear for the clinicians cleared in each week of the window.</summary>
    public List<InsightWeekModel> TimeToClearByWeek { get; internal set; } = [];
}

public class InsightTrendQueryModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.MetricSnapshot.MaxLengthValues.MetricKey)]
    public string Key { get; set; }

    /// <summary>How many weeks back (1 to 52). Defaults to 12.</summary>
    [Required]
    [Range(1, 52)]
    public int Weeks { get; set; } = 12;

    public Guid? BrandId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Key) && !Utilities.InsightKeys.All.Contains(Key))
            yield return new ValidationResult("That is not a metric.", [nameof(Key)]);
    }
}

[ReadOnly(true)]
public class InsightPointModel : AbstractValidatableModel, IModel
{
    [Required]
    [LocalDateRange]
    public LocalDate Date { get; internal set; }

    [Required]
    public decimal Value { get; internal set; }
}

[ReadOnly(true)]
public class InsightTrendModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.MetricSnapshot.MaxLengthValues.MetricKey)]
    public string Key { get; internal set; }

    public Guid? BrandId { get; internal set; }

    public List<InsightPointModel> Points { get; internal set; } = [];
}

/// <summary>An assignment whose clinician is not ready, and what that puts at risk.</summary>
[ReadOnly(true)]
public class AtRiskPlacementModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid AssignmentId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName + DbEntity.Clinician.MaxLengthValues.LastName + 1)]
    public string ClinicianName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Facility.MaxLengthValues.Name)]
    public string FacilityName { get; internal set; }

    [Required]
    [LocalDateRange]
    public LocalDate StartDate { get; internal set; }

    [Required]
    [LocalDateRange]
    public LocalDate EndDate { get; internal set; }

    [Required]
    [EnumDataType(typeof(ReadinessStatusConstants))]
    public ReadinessStatusConstants ReadinessStatus { get; internal set; }

    /// <summary>What lapses or is missing, in words.</summary>
    [MaxLength(500)]
    public string? Reason { get; internal set; }

    /// <summary>The date a credential lapses, when that is the trouble.</summary>
    [LocalDateRange]
    public LocalDate? LapsesOn { get; internal set; }

    /// <summary>Null when the assignment has no bill rate or hours on it.</summary>
    public decimal? AmountAtRisk { get; internal set; }
}
