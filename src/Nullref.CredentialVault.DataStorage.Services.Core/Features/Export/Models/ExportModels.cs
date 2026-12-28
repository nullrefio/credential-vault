using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Models;

/// <summary>One row of the export log: who downloaded what, when, and the hash of the exact file.</summary>
[ReadOnly(true)]
public class ReportExportModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.ReportExport.Id))]
    public Guid ExportId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ReportExport.MaxLengthValues.ReportKey)]
    [Sortable(MappedField = nameof(DbEntity.ReportExport.ReportKey))]
    public string ReportKey { get; internal set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ReportFormatConstants))]
    public ReportFormatConstants Format { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ReportExport.MaxLengthValues.FileName)]
    public string FileName { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.ReportExport.MaxLengthValues.Parameters)]
    public string? Parameters { get; internal set; }

    public int? RowCount { get; internal set; }

    [Required]
    public int ByteCount { get; internal set; }

    [Required]
    [MaxLength(DbEntity.ReportExport.MaxLengthValues.FileSha256)]
    public string FileSha256 { get; internal set; } = string.Empty;

    [Required]
    public Guid StaffUserId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.StaffUser.MaxLengthValues.DisplayName)]
    public string StaffName { get; internal set; } = string.Empty;

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.ReportExport.CreatedTimestamp))]
    public LocalDateTime ExportedTimestamp { get; internal set; }
}

public class ReportExportQueryModel : PagingCriteriaModel, IValidatableObject
{
    [MaxLength(DbEntity.ReportExport.MaxLengthValues.ReportKey)]
    public string? ReportKey { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
