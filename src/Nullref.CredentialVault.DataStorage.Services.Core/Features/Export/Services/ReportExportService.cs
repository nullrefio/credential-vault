using System.Security.Cryptography;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Services;

public interface IReportExportService
{
    /// <summary>The export log, newest first. Admin only.</summary>
    [QueryMethod]
    Task<PaginatedResponseModel<ReportExportModel>> Get(ReportExportQueryModel query);

    /// <summary>
    /// Writes a finished report as CSV or PDF and logs it. For report services only: the caller has already checked access and built
    /// the document from rows that caller may see.
    /// </summary>
    Task<ExportFile> Produce(DbEntity.StaffUser caller, ReportDocument document, ReportRequest request);
}

/// <summary>
/// Turns a <see cref="ReportDocument"/> into the file a staff member downloads and writes the export log row in the same save. Report
/// services build the document from access-scoped queries and call <see cref="Produce"/>; this is the one place a file leaves the
/// system, so it is the one place that logs it. CSV is the document's first table; PDF is the whole document.
/// </summary>
[ScopedLifetime]
public class ReportExportService : ServiceBase, IReportExportService
{
    public const string PdfContentType = "application/pdf";
    public const string CsvContentType = "text/csv; charset=utf-8";

    private readonly IPdfRenderer _pdf;
    private readonly ReportSettings _settings;

    public ReportExportService(IServiceConfiguration serviceConfiguration, IPdfRenderer pdf, ReportSettings settings)
        : base(serviceConfiguration)
    {
        _pdf = pdf.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<ReportExportModel>> Get(ReportExportQueryModel query)
    {
        query.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin);

        var lambda = _context.ReportExport
            .AsNoTracking()
            .Include(x => x.StaffUser)
            .Where(x => query.ReportKey == null || x.ReportKey == query.ReportKey)
            .WhereContainsCi(query.Search?.Trim(), x => x.FileName, x => x.ReportKey, x => x.StaffUser.DisplayName);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        if (string.IsNullOrWhiteSpace(query.Order))
            query.Order = nameof(ReportExportModel.ExportedTimestamp) + ",desc";

        return await lambda
            .Mapper(query, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(cacher);
    }

    /// <summary>
    /// Writes the file and its log row. The caller has already checked access and built <paramref name="document"/> from rows that
    /// caller may see. Throws a validation failure when a CSV is asked of a report that has no table.
    /// </summary>
    public async Task<ExportFile> Produce(DbEntity.StaffUser caller, ReportDocument document, ReportRequest request)
    {
        document.AgencyName = _settings.AgencyName;
        document.GeneratedBy = caller.DisplayName;
        document.GeneratedAtUtc = _dateService.CurrentDate;

        byte[] bytes;
        int? rowCount = null;
        string extension;
        string contentType;
        switch (request.Format)
        {
            case ReportFormatConstants.Pdf:
                bytes = _pdf.Render(document);
                extension = "pdf";
                contentType = PdfContentType;
                break;
            case ReportFormatConstants.Csv:
                var table = document.Sections.Select(x => x.Table).FirstOrDefault(x => x is not null)
                    ?? throw ValidationFailure.For("format", "This report is only available as a PDF.");
                bytes = ReportCsv.Write(table.Headers, table.Rows);
                rowCount = table.Rows.Count;
                extension = "csv";
                contentType = CsvContentType;
                break;
            default:
                throw ValidationFailure.For("format", "Choose CSV or PDF.");
        }

        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var fileName = $"{request.FileBaseName}.{extension}";
        _context.ReportExport.Add(new DbEntity.ReportExport
        {
            StaffUserId = caller.Id,
            ReportKey = request.Key,
            Format = request.Format,
            FileName = fileName,
            Parameters = request.Parameters,
            RowCount = rowCount,
            ByteCount = bytes.Length,
            FileSha256 = sha,
        });
        await _context.SaveChangesAsync();

        return new ExportFile(bytes, fileName, contentType, sha);
    }
}
