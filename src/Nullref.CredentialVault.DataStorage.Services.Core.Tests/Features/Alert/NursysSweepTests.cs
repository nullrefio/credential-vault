using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;
using Nullref.CredentialVault.Integrations.Licensing.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Alert;

public class NursysSweepTests : TestBase
{
    public NursysSweepTests(ITestOutputHelper output) : base(output)
    {
    }

    private MonitoringSweeps Sweeps(bool simulate = true)
        => new(serviceConfiguration, Status, Alerts, Exclusions, Verification(new NursysLicenseVerifier(NursysGateway(simulate))), npiData, notifications, Outbox, messaging, Readiness,
            new Core.Features.Insight.Services.InsightService(serviceConfiguration), NursysGateway(simulate), Screening(), Integrations(), Vms());

    private async Task<DbEntity.Credential> NurseLicense(string number = "RN123456", bool demo = true)
    {
        Clinician.IsDemo = demo;
        Clinician.Profession = "Registered Nurse";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var license = AddCredential(Clinician.Id, number: number, expiry: new DateTime(2028, 8, 31, 0, 0, 0, DateTimeKind.Utc));
        await Verification(new NursysLicenseVerifier(NursysGateway())).RunAutomaticAsSystem(license.Id);
        context.ChangeTracker.Clear();
        return license;
    }

    [Fact]
    public async Task AVerifiedNurseLicense_GetsAnEnrollmentRow_OnceAndTheSweepEnrollsIt()
    {
        var license = await NurseLicense();
        await Verification(new NursysLicenseVerifier(NursysGateway())).RunAutomaticAsSystem(license.Id);

        var requested = await context.NursysEnrollment.AsNoTracking().SingleAsync();
        Assert.Equal(NursysEnrollmentStatusConstants.Requested, requested.Status);

        await Sweeps().RunNursysSweep();

        var enrolled = await context.NursysEnrollment.AsNoTracking().SingleAsync();
        Assert.Equal(NursysEnrollmentStatusConstants.Enrolled, enrolled.Status);
        Assert.NotNull(enrolled.EnrolledTimestamp);
    }

    [Fact]
    public async Task ADisciplineNotice_FlagsTheLicenseAndRaisesOneAlert_EvenIfTheSweepRunsAgain()
    {
        var license = await NurseLicense("RN123477");

        Assert.Equal(1, await Sweeps().RunNursysSweep());
        Assert.Equal(0, await Sweeps().RunNursysSweep());

        var alert = await context.Alert.AsNoTracking().SingleAsync();
        Assert.Equal(AlertTypeConstants.NursysDiscipline, alert.Type);
        Assert.Equal(CredentialStatusConstants.Flagged, (await context.Credential.AsNoTracking().SingleAsync(x => x.Id == license.Id)).Status);
        Assert.Contains(await context.Verification.AsNoTracking().ToListAsync(), x => x.Source == VerificationSourceConstants.Nursys && x.Status == VerificationStatusConstants.Discrepancy);
        Assert.NotNull((await context.NursysEnrollment.AsNoTracking().SingleAsync()).LastNotificationTimestamp);
    }

    [Fact]
    public async Task ACleanLicense_RaisesNothing()
    {
        await NurseLicense();

        Assert.Equal(0, await Sweeps().RunNursysSweep());
        Assert.Empty(context.Alert);
    }

    [Fact]
    public async Task ARemovedLicense_IsWithdrawn()
    {
        var license = await NurseLicense();
        await Sweeps().RunNursysSweep();
        var row = await context.Credential.SingleAsync(x => x.Id == license.Id);
        row.DeletedAt = Now;
        await context.SaveChangesAsync();

        await Sweeps().RunNursysSweep();

        Assert.Equal(NursysEnrollmentStatusConstants.Withdrawn, (await context.NursysEnrollment.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task ARealClinician_IsNeverEnrolledBySimulation()
    {
        // A request row for a real clinician (made by a person's Nursys check once the real gateway exists) stays requested.
        var license = await NurseLicense(demo: false);
        context.NursysEnrollment.Add(new DbEntity.NursysEnrollment { ClinicianId = Clinician.Id, CredentialId = license.Id });
        await context.SaveChangesAsync();

        await Sweeps().RunNursysSweep();

        Assert.Equal(NursysEnrollmentStatusConstants.Requested, (await context.NursysEnrollment.AsNoTracking().SingleAsync()).Status);
    }
}
