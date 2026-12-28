using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Services;
using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Alert;

public class MonitoringSweepsTests : TestBase
{
    private const string Npi = "1234567893";

    public MonitoringSweepsTests(ITestOutputHelper output) : base(output)
    {
    }

    private MonitoringSweeps Sweeps() => new(serviceConfiguration, Status, Alerts, Exclusions, Verification(), npiData, notifications, Outbox, messaging, Readiness, new InsightService(serviceConfiguration), NursysGateway(), Screening(), Integrations(), Vms());

    // ---------------------------------------------------------------- brackets (pure)

    [Theory]
    [InlineData(200, null)]
    [InlineData(91, null)]
    [InlineData(90, AlertTypeConstants.Expiring90Days)]
    [InlineData(61, AlertTypeConstants.Expiring90Days)]
    [InlineData(60, AlertTypeConstants.Expiring60Days)]
    [InlineData(31, AlertTypeConstants.Expiring60Days)]
    [InlineData(30, AlertTypeConstants.Expiring30Days)]
    [InlineData(8, AlertTypeConstants.Expiring30Days)]
    [InlineData(7, AlertTypeConstants.Expiring7Days)]
    [InlineData(0, AlertTypeConstants.Expiring7Days)]
    [InlineData(-1, AlertTypeConstants.Expired)]
    public void AlertFor_DaysToExpiry_TightestBracket(int days, AlertTypeConstants? expected)
    {
        var today = new DateTime(2026, 6, 15);

        var alert = MonitoringSweeps.AlertFor(today.AddDays(days), today, Guid.NewGuid());

        Assert.Equal(expected, alert?.Type);
    }

    [Fact]
    public void AlertFor_RenewedExpiryDate_UsesADifferentKey()
    {
        var today = new DateTime(2026, 6, 15);
        var id = Guid.NewGuid();

        var before = MonitoringSweeps.AlertFor(today.AddDays(20), today, id);
        var renewedThenNearAgain = MonitoringSweeps.AlertFor(today.AddDays(25), today, id);

        Assert.NotEqual(before!.Value.Key, renewedThenNearAgain!.Value.Key);
    }

    [Theory]
    [InlineData(200, null)]
    [InlineData(61, null)]
    [InlineData(60, 60)]
    [InlineData(31, 60)]
    [InlineData(30, 30)]
    [InlineData(15, 30)]
    [InlineData(14, 14)]
    [InlineData(8, 14)]
    [InlineData(7, 7)]
    [InlineData(0, 7)]
    [InlineData(-1, null)]
    public void ReminderFor_DaysToExpiry_TightestWindow(int days, int? expected)
    {
        var today = new DateTime(2026, 6, 15);

        var reminder = MonitoringSweeps.ReminderFor(today.AddDays(days), today, Guid.NewGuid());

        Assert.Equal(expected, reminder?.Window);
    }

    [Fact]
    public async Task RunExpirySweep_CredentialInAWindow_AsksForOneClinicianReminderWithTheWindowKey()
    {
        var credential = AddCredential(Clinician.Id, expiry: Now.AddDays(20));

        await Sweeps().RunExpirySweep();

        var reminder = Assert.Single(notifications.Reminders);
        Assert.Equal((Clinician.Id, credential.Id), (reminder.ClinicianId, reminder.CredentialId));
        Assert.EndsWith(":30", reminder.DedupeKey);
    }

    [Fact]
    public async Task RunExpirySweep_ExpiredCredential_AlertButNoReminder()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(-3));

        await Sweeps().RunExpirySweep();

        Assert.Empty(notifications.Reminders);
    }

    // ---------------------------------------------------------------- expiry sweep

    [Fact]
    public async Task RunExpirySweep_CredentialWithTwentyDaysLeft_OneThirtyDayAlertNotThree()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(20));

        var raised = await Sweeps().RunExpirySweep();

        Assert.Equal(1, raised);
        Assert.Equal(AlertTypeConstants.Expiring30Days, (await context.Alert.AsNoTracking().SingleAsync()).Type);
        Assert.Single(notifications.Alerts);
    }

    [Fact]
    public async Task RunExpirySweep_RunTwice_RaisesNothingTheSecondTime()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(20));

        await Sweeps().RunExpirySweep();
        var second = await Sweeps().RunExpirySweep();

        Assert.Equal(0, second);
        Assert.Equal(1, await context.Alert.CountAsync());
    }

    [Fact]
    public async Task RunExpirySweep_TimePassesIntoTheNextBracket_RaisesTheNextAlert()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(20));
        await Sweeps().RunExpirySweep();

        Now = Now.AddDays(15); // five days left
        var raised = await Sweeps().RunExpirySweep();

        Assert.Equal(1, raised);
        Assert.Contains(await context.Alert.AsNoTracking().ToListAsync(), x => x.Type == AlertTypeConstants.Expiring7Days);
    }

    [Fact]
    public async Task RunExpirySweep_PastExpiry_RaisesExpiredOnce()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(-3));

        await Sweeps().RunExpirySweep();
        await Sweeps().RunExpirySweep();

        Assert.Equal(AlertTypeConstants.Expired, (await context.Alert.AsNoTracking().SingleAsync()).Type);
    }

    [Fact]
    public async Task RunExpirySweep_RecomputesStatusFromTheClock()
    {
        var credential = AddCredential(Clinician.Id, expiry: Now.AddDays(30), status: CredentialStatusConstants.Verified);
        AddVerification(credential.Id, VerificationStatusConstants.Verified);

        await Sweeps().RunExpirySweep();

        Assert.Equal(CredentialStatusConstants.Expiring, (await context.Credential.AsNoTracking().SingleAsync(x => x.Id == credential.Id)).Status);
    }

    [Fact]
    public async Task RunExpirySweep_FarOffDeletedAndUndatedCredentials_RaiseNothing()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(400));
        AddCredential(Clinician.Id, expiry: null);
        var deleted = AddCredential(Clinician.Id, expiry: Now.AddDays(5));
        deleted.DeletedAt = Now;
        context.SaveChanges();

        var raised = await Sweeps().RunExpirySweep();

        Assert.Equal(0, raised);
    }

    // ---------------------------------------------------------------- change feed

    private DbEntity.Clinician WatchedClinician(params NpiExclusionEntry[] exclusions)
    {
        var clinician = AddClinician(Npi);
        npiData.Records[Npi] = new NpiProviderRecord { Npi = Npi, Found = true, Exclusions = exclusions.ToList() };
        return clinician;
    }

    private static NpiChange Change(long sequence, string type, string npi = Npi)
        => new() { Sequence = sequence, Npi = npi, ChangeType = type, Summary = "test", DetectedTimestamp = new DateTime(2026, 6, 15) };

    [Fact]
    public async Task RunChangeFeedSweep_ExclusionAdded_RechecksAndAlertsOnce()
    {
        var clinician = WatchedClinician(new NpiExclusionEntry { ListName = "OIG LEIE", IsCurrent = true });
        npiData.Changes.Add(Change(5, NpiChangeTypes.ExclusionAdded));

        await Sweeps().RunChangeFeedSweep();

        Assert.Equal(AlertTypeConstants.ExclusionHit, (await context.Alert.AsNoTracking().SingleAsync(x => x.ClinicianId == clinician.Id)).Type);
        Assert.Equal(1, await context.ExclusionCheck.CountAsync(x => x.ClinicianId == clinician.Id));
        Assert.Equal(5, (await context.NpiFeedCursor.AsNoTracking().SingleAsync()).AfterSequence);
    }

    [Fact]
    public async Task RunChangeFeedSweep_ExclusionAddedButListsDoNotConfirm_StillAlertsFromTheEvent()
    {
        WatchedClinician(); // NpiData's lists show nothing yet
        npiData.Changes.Add(Change(5, NpiChangeTypes.ExclusionAdded));

        await Sweeps().RunChangeFeedSweep();

        Assert.Equal(AlertTypeConstants.ExclusionHit, (await context.Alert.AsNoTracking().SingleAsync()).Type);
    }

    [Fact]
    public async Task RunChangeFeedSweep_ResumesFromTheCursor()
    {
        WatchedClinician();
        npiData.Changes.Add(Change(5, NpiChangeTypes.LicenseStatusChanged));
        await Sweeps().RunChangeFeedSweep();
        var alertsAfterFirst = await context.Alert.CountAsync();

        var idle = await Sweeps().RunChangeFeedSweep();
        Assert.Equal(0, idle);
        Assert.Equal(alertsAfterFirst, await context.Alert.CountAsync());

        npiData.Changes.Add(Change(6, NpiChangeTypes.MedicareRevoked));
        await Sweeps().RunChangeFeedSweep();

        Assert.Equal(6, (await context.NpiFeedCursor.AsNoTracking().SingleAsync()).AfterSequence);
        Assert.Contains(await context.Alert.AsNoTracking().ToListAsync(), x => x.Type == AlertTypeConstants.MedicareRevoked);
    }

    [Fact]
    public async Task RunChangeFeedSweep_NpiDataDown_DoesNotAdvanceTheCursor()
    {
        WatchedClinician();
        npiData.Changes.Add(Change(5, NpiChangeTypes.LicenseStatusChanged));
        npiData.Unavailable = true;

        var raised = await Sweeps().RunChangeFeedSweep();

        Assert.Equal(0, raised);
        Assert.Equal(0, await context.NpiFeedCursor.Where(x => x.AfterSequence > 0).CountAsync());

        npiData.Unavailable = false;
        await Sweeps().RunChangeFeedSweep();
        Assert.Equal(AlertTypeConstants.LicenseStatusChanged, (await context.Alert.AsNoTracking().SingleAsync()).Type);
    }

    [Fact]
    public async Task RunChangeFeedSweep_ChangesForNpisWeDoNotHold_Ignored()
    {
        WatchedClinician();
        npiData.Changes.Add(Change(5, NpiChangeTypes.ExclusionAdded, npi: "9999999999"));

        await Sweeps().RunChangeFeedSweep();

        Assert.Equal(0, await context.Alert.CountAsync());
    }

    [Fact]
    public async Task RunChangeFeedSweep_UnwatchedChangeTypes_Ignored()
    {
        WatchedClinician();
        npiData.Changes.Add(Change(5, "SomethingNobodyWatches"));

        await Sweeps().RunChangeFeedSweep();

        Assert.Equal(0, await context.Alert.CountAsync());
    }

    [Fact]
    public async Task RunChangeFeedSweep_NoClinicianHoldsAnNpi_DoesNothing()
    {
        var raised = await Sweeps().RunChangeFeedSweep();

        Assert.Equal(0, raised);
        Assert.Empty(npiData.RecordCalls);
    }

    // ---------------------------------------------------------------- alerts

    [Fact]
    public async Task Acknowledge_Twice_KeepsTheFirstPersonAndTime()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(20));
        await Sweeps().RunExpirySweep();
        var alert = await context.Alert.AsNoTracking().SingleAsync();
        var first = AddStaff(StaffRoleConstants.Credentialer);
        SignInAs(first.Id);
        await Alerts.Acknowledge(alert.Id);

        Now = Now.AddHours(2);
        SignInAs(Admin.Id);
        var again = await Alerts.Acknowledge(alert.Id);

        Assert.Equal(first.Id, again.AcknowledgedByUserId);
    }

    [Fact]
    public async Task Acknowledge_AsViewer_Forbidden()
    {
        AddCredential(Clinician.Id, expiry: Now.AddDays(20));
        await Sweeps().RunExpirySweep();
        var alert = await context.Alert.AsNoTracking().SingleAsync();
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Alerts.Acknowledge(alert.Id));
    }
}
