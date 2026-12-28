using System.Security.Cryptography;
using System.Text;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Export;

public class ReportExportServiceTests : TestBase
{
    public ReportExportServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private static ReportDocument Document() => new()
    {
        Title = "Expirations",
        Sections =
        [
            new ReportSection
            {
                Heading = "Credentials",
                Table = new ReportTable { Headers = ["Clinician", "Expires"], Rows = [["Dana Reyes", "2027-01-02"], ["=cmd", "2027-02-03"]] },
            },
        ],
    };

    [Fact]
    public async Task Csv_IsWrittenAndLogged_WithTheHashOfTheExactBytes()
    {
        var caller = await context.StaffUser.AsNoTracking().FirstAsync(x => x.Id == Admin.Id);

        var file = await Exports.Produce(caller, Document(), new ReportRequest("expirations", ReportFormatConstants.Csv, "expirations-2026-10-27", "{\"days\":90}"));

        Assert.Equal("expirations-2026-10-27.csv", file.FileName);
        Assert.Contains("'=cmd", Encoding.UTF8.GetString(file.Bytes));
        var log = await context.ReportExport.AsNoTracking().SingleAsync();
        Assert.Equal(caller.Id, log.StaffUserId);
        Assert.Equal("expirations", log.ReportKey);
        Assert.Equal(ReportFormatConstants.Csv, log.Format);
        Assert.Equal(2, log.RowCount);
        Assert.Equal(file.Bytes.Length, log.ByteCount);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(file.Bytes)), log.FileSha256);
        Assert.Equal("{\"days\":90}", log.Parameters);
    }

    [Fact]
    public async Task Pdf_CarriesTheAgencyAndTheCaller_AndIsLogged()
    {
        var caller = await context.StaffUser.AsNoTracking().FirstAsync(x => x.Id == Admin.Id);
        var document = Document();

        var file = await Exports.Produce(caller, document, new ReportRequest("expirations", ReportFormatConstants.Pdf, "expirations"));

        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(file.Bytes, 0, 5));
        Assert.Equal("Test Agency", document.AgencyName);
        Assert.Equal(caller.DisplayName, document.GeneratedBy);
        var log = await context.ReportExport.AsNoTracking().SingleAsync();
        Assert.Equal(ReportFormatConstants.Pdf, log.Format);
        Assert.Null(log.RowCount);
        Assert.Equal(file.Sha256, log.FileSha256);
    }

    [Fact]
    public async Task Csv_OfAReportWithNoTable_IsRefused_AndNothingIsLogged()
    {
        var caller = await context.StaffUser.AsNoTracking().FirstAsync(x => x.Id == Admin.Id);
        var narrative = new ReportDocument { Title = "File", Sections = [new ReportSection { Heading = "Only text", Paragraphs = ["x"] }] };

        await Assert.ThrowsAsync<RequestValidationException>(() => Exports.Produce(caller, narrative, new ReportRequest("file", ReportFormatConstants.Csv, "file")));

        Assert.Empty(context.ReportExport);
    }

    [Fact]
    public async Task TheLog_IsForAdminsOnly_NewestFirst()
    {
        var caller = await context.StaffUser.AsNoTracking().FirstAsync(x => x.Id == Admin.Id);
        await Exports.Produce(caller, Document(), new ReportRequest("a", ReportFormatConstants.Csv, "a"));
        Now = Now.AddMinutes(5);
        await Exports.Produce(caller, Document(), new ReportRequest("b", ReportFormatConstants.Csv, "b"));

        var rows = (await Exports.Get(new ReportExportQueryModel())).Items;
        Assert.Equal(["b", "a"], rows.Select(x => x.ReportKey).ToArray());
        Assert.Equal(caller.DisplayName, rows[0].StaffName);
        Assert.Single((await Exports.Get(new ReportExportQueryModel { ReportKey = "a" })).Items);

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Exports.Get(new ReportExportQueryModel()));
    }
}
