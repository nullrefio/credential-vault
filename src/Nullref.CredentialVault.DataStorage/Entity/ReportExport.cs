namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// Every report, file and packet PDF a staff member downloads: who, what, when, with which parameters, and the SHA-256 of the exact
/// bytes handed over. Append-only, like the packet access log. Written in the same request as the download.
/// </summary>
public class ReportExport : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ReportKey = 100;
        public const int FileName = 200;
        public const int Parameters = 2000;
        public const int FileSha256 = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid StaffUserId { get; set; }

    /// <summary>Which report, e.g. <c>compliance</c>, <c>expirations</c>, <c>clinician-file</c>, <c>packet</c>.</summary>
    [Required, Indexed, MaxLength(MaxLengthValues.ReportKey)]
    public string ReportKey { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(ReportFormatConstants))]
    public ReportFormatConstants Format { get; set; } = ReportFormatConstants.Unknown;

    [Required, MaxLength(MaxLengthValues.FileName)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>What was asked for (dates, brand, clinician), as JSON text.</summary>
    [MaxLength(MaxLengthValues.Parameters)]
    public string? Parameters { get; set; }

    public int? RowCount { get; set; }

    [Required]
    public int ByteCount { get; set; }

    /// <summary>Lower-case hex SHA-256 of the file as delivered.</summary>
    [Required, MaxLength(MaxLengthValues.FileSha256)]
    public string FileSha256 { get; set; } = string.Empty;

    public virtual StaffUser StaffUser { get; set; } = null!;
}
