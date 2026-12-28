using System.Text;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Report;

public class ReportServiceTests : TestBase
{
    public ReportServiceTests(ITestOutputHelper output) : base(output)
    {
        // Entities are stamped by the real clock, so look at the reports from just after it.
        Now = DateTime.UtcNow.Date.AddDays(1).AddHours(12);
    }

    private ReportService Reports => new(serviceConfiguration, Exports);

    private static string Csv(ExportFile file) => Encoding.UTF8.GetString(file.Bytes);

    private static bool IsPdf(ExportFile file) => file.Bytes.Length > 4 && file.Bytes[0] == '%' && file.Bytes[1] == 'P';

    private static ComplianceReportQueryModel Compliance(int daysAgo = 0) => new() { Format = ReportFormatConstants.Csv, DaysAgo = daysAgo };

    [Fact]
    public async Task Compliance_ListsEachCredentialWithItsStatusAndLastCheck_AndIsLogged()
    {
        var verified = AddCredential(Clinician.Id, expiry: Now.AddDays(200), number: "TX-1", status: CredentialStatusConstants.Verified);
        AddVerification(verified.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataStateBoard, Now.AddDays(-1));
        AddCredential(Clinician.Id, CredentialTypeConstants.TbTest, null, number: "TB-1", expiry: Now.AddDays(10));

        var file = await Reports.GetCompliance(Compliance());

        var text = Csv(file);
        Assert.Contains("\"TX-1\"", text);
        Assert.Contains("\"NpiDataStateBoard\"", text);
        Assert.Contains("\"TB-1\"", text);
        Assert.EndsWith(".csv", file.FileName);
        var log = await context.ReportExport.AsNoTracking().SingleAsync();
        Assert.Equal("compliance", log.ReportKey);
        Assert.Equal(file.Sha256, log.FileSha256);
    }

    [Fact]
    public async Task Compliance_CanBeFilteredByBrandAndFacility_AndPdfIsAvailable()
    {
        var placed = AddClinician();
        AddCredential(placed.Id, number: "PLACED-1", expiry: Now.AddDays(100));
        AddCredential(Clinician.Id, number: "ELSEWHERE-1", expiry: Now.AddDays(100));
        var facility = AddFacility("TX", "Memorial");
        var set = AddRequirementSet(facility.Id);
        context.Assignment.Add(new DbEntity.Assignment
        {
            ClinicianId = placed.Id, FacilityId = facility.Id, RequirementSetId = set.Id,
            StartDate = Now.AddDays(5), EndDate = Now.AddDays(90), Status = AssignmentStatusConstants.Pending,
        });
        await context.SaveChangesAsync();

        var atFacility = Csv(await Reports.GetCompliance(new ComplianceReportQueryModel { Format = ReportFormatConstants.Csv, FacilityId = facility.Id }));
        var otherBrand = Csv(await Reports.GetCompliance(new ComplianceReportQueryModel { Format = ReportFormatConstants.Csv, BrandId = Guid.NewGuid() }));
        var pdf = await Reports.GetCompliance(new ComplianceReportQueryModel { Format = ReportFormatConstants.Pdf });

        Assert.Contains("PLACED-1", atFacility);
        Assert.DoesNotContain("ELSEWHERE-1", atFacility);
        Assert.DoesNotContain("PLACED-1", otherBrand);
        Assert.True(IsPdf(pdf));
    }

    [Fact]
    public async Task Compliance_AsOfAnEarlierDay_LeavesOutWhatWasNotThereYet()
    {
        AddCredential(Clinician.Id, number: "NEW-1", expiry: Now.AddDays(100));

        var lastYear = Csv(await Reports.GetCompliance(Compliance(daysAgo: 3000)));

        Assert.DoesNotContain("NEW-1", lastYear);
    }

    [Fact]
    public async Task Expirations_SoonestFirst_IncludingLapsed_AndLeavingOutTheFarOnes()
    {
        AddCredential(Clinician.Id, number: "LAPSED-1", expiry: Now.AddDays(-5));
        AddCredential(Clinician.Id, number: "SOON-1", expiry: Now.AddDays(20));
        AddCredential(Clinician.Id, number: "FAR-1", expiry: Now.AddDays(400));

        var text = Csv(await Reports.GetExpirations(new ExpirationReportQueryModel { Format = ReportFormatConstants.Csv, Days = 90 }));

        Assert.Contains("LAPSED-1", text);
        Assert.Contains("SOON-1", text);
        Assert.DoesNotContain("FAR-1", text);
        Assert.True(text.IndexOf("LAPSED-1", StringComparison.Ordinal) < text.IndexOf("SOON-1", StringComparison.Ordinal));
        Assert.Contains("Lapsed 5 days ago", text);
    }

    [Fact]
    public async Task ExclusionScreening_ListsChecksInTheWindowOnly()
    {
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ClinicianId = Clinician.Id, ListName = "OIG LEIE", Source = VerificationSourceConstants.NpiDataExclusion, Outcome = ExclusionOutcomeConstants.Clear, CheckedTimestamp = Now.AddDays(-3) });
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ClinicianId = Clinician.Id, ListName = "OLD LIST", Source = VerificationSourceConstants.NpiDataExclusion, Outcome = ExclusionOutcomeConstants.Clear, CheckedTimestamp = Now.AddDays(-100) });
        await context.SaveChangesAsync();

        var text = Csv(await Reports.GetExclusionScreening(new WindowReportQueryModel { Format = ReportFormatConstants.Csv, Days = 30 }));

        Assert.Contains("OIG LEIE", text);
        Assert.Contains("Automatic", text);
        Assert.DoesNotContain("OLD LIST", text);
    }

    [Fact]
    public async Task VerificationActivity_NamesWhoChecked_AndPacketAccessShowsViews()
    {
        var credential = AddCredential(Clinician.Id, status: CredentialStatusConstants.Verified);
        var check = AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.Manual, Now.AddDays(-2));
        check.CheckedByUserId = Admin.Id;
        var packet = new DbEntity.Packet { ClinicianId = Clinician.Id, Title = "Onboarding packet", TokenHash = new string('b', 64), ExpiresTimestamp = Now.AddDays(10), CreatedByUserId = Admin.Id };
        context.Packet.Add(packet);
        context.PacketAccess.Add(new DbEntity.PacketAccess { PacketId = packet.Id, AccessedTimestamp = Now.AddDays(-1), IpAddress = "203.0.113.9" });
        await context.SaveChangesAsync();

        var activity = Csv(await Reports.GetVerificationActivity(new WindowReportQueryModel { Format = ReportFormatConstants.Csv, Days = 30 }));
        var access = Csv(await Reports.GetPacketAccess(new WindowReportQueryModel { Format = ReportFormatConstants.Csv, Days = 30 }));

        Assert.Contains(Admin.DisplayName, activity);
        Assert.Contains("Onboarding packet", access);
        Assert.Contains("203.0.113.9", access);
        Assert.Equal(2, await context.ReportExport.CountAsync());
    }

    [Fact]
    public async Task OnlyCredentialersExecutivesAndAdminsMayRunReports()
    {
        foreach (var role in new[] { StaffRoleConstants.Recruiter, StaffRoleConstants.Viewer })
        {
            SignInAs(AddStaff(role).Id);
            await Assert.ThrowsAsync<ForbiddenException>(() => Reports.GetCompliance(Compliance()));
        }

        SignInAs(AddStaff(StaffRoleConstants.Executive).Id);
        Assert.NotEmpty((await Reports.GetExpirations(new ExpirationReportQueryModel { Format = ReportFormatConstants.Csv })).Bytes);
        Assert.Equal(1, await context.ReportExport.CountAsync());
    }
}
