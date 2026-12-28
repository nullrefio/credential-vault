using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Models;

/// <summary>Which file to produce. Every report is a table, so CSV and PDF both work.</summary>
public class ReportFormatModel : IValidatableObject, IModel
{
    [Required, EnumDataType(typeof(ReportFormatConstants))]
    public ReportFormatConstants Format { get; set; } = ReportFormatConstants.Pdf;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>Every credential on file as it stood at the end of a day, optionally for one brand or one facility's placements.</summary>
public class ComplianceReportQueryModel : ReportFormatModel
{
    /// <summary>0 is today (the day is counted back, UTC).</summary>
    [Required, Range(0, 3650)]
    public int DaysAgo { get; set; }

    public Guid? BrandId { get; set; }

    /// <summary>Only clinicians with a current or upcoming assignment at this facility.</summary>
    public Guid? FacilityId { get; set; }
}

/// <summary>Credentials that have lapsed or lapse within a number of days.</summary>
public class ExpirationReportQueryModel : ReportFormatModel
{
    [Required, Range(1, 365)]
    public int Days { get; set; } = 90;
}

/// <summary>Activity over the last number of days.</summary>
public class WindowReportQueryModel : ReportFormatModel
{
    [Required, Range(1, 3650)]
    public int Days { get; set; } = 30;
}
