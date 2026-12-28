using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Insight;

public class InsightServiceTests : TestBase
{
    public InsightServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    /// <summary>The audit column has no public setter, so a test that needs an older row sets it through the change tracker.</summary>
    private void Created(object entity, DateTime when)
    {
        context.Entry(entity).Property(nameof(DbEntity.Clinician.CreatedTimestamp)).CurrentValue = when;
        context.SaveChanges();
    }

    private InsightService Insights => new(serviceConfiguration);

    private async Task<decimal?> Metric(string key, int days = 30, Guid? brandId = null)
    {
        var summary = await Insights.Summary(new InsightQueryModel { Days = days, BrandId = brandId });
        return summary.Metrics.Single(x => x.Key == key).Value;
    }

    private DbEntity.Assignment AddAssignment(Guid clinicianId, int startsInDays, int lastsDays, ReadinessStatusConstants readiness,
        decimal? rate = 100m, decimal? hours = 35m, AssignmentStatusConstants status = AssignmentStatusConstants.Confirmed)
    {
        var facility = AddFacility("TX", $"F{Guid.NewGuid():N}"[..8]);
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.StateLicense));
        var assignment = new DbEntity.Assignment
        {
            ClinicianId = clinicianId,
            FacilityId = facility.Id,
            RequirementSetId = set.Id,
            StartDate = Now.Date.AddDays(startsInDays),
            EndDate = Now.Date.AddDays(startsInDays + lastsDays),
            Status = status,
            ReadinessStatus = readiness,
            BillRateHourly = rate,
            HoursPerWeek = hours,
        };
        context.Assignment.Add(assignment);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return assignment;
    }

    [Fact]
    public async Task OnlyAdminAndExecutiveRead()
    {
        await Insights.Summary(new InsightQueryModel());
        SignInAs(AddStaff(StaffRoleConstants.Executive).Id);
        await Insights.Summary(new InsightQueryModel());

        foreach (var role in new[] { StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter, StaffRoleConstants.Viewer })
        {
            SignInAs(AddStaff(role).Id);
            await Assert.ThrowsAsync<ForbiddenException>(() => Insights.Summary(new InsightQueryModel()));
            await Assert.ThrowsAsync<ForbiddenException>(() => Insights.AtRisk(new InsightQueryModel()));
        }
    }

    [Fact]
    public async Task AnEmptyAgency_GivesNullsAndZeroes_NotErrors()
    {
        var summary = await Insights.Summary(new InsightQueryModel());
        Assert.Equal(InsightKeys.All.Count, summary.Metrics.Count);
        Assert.Null(summary.Metrics.Single(x => x.Key == InsightKeys.ReadinessRate).Value);
        Assert.Equal(0m, summary.Metrics.Single(x => x.Key == InsightKeys.QueuePending).Value);
        Assert.Equal(0m, summary.Metrics.Single(x => x.Key == InsightKeys.RevenueAtRisk).Value);
    }

    [Fact]
    public async Task ReadinessRate_CountsActiveAndSoonStarting_NotFarOffOrFinished()
    {
        AddAssignment(Clinician.Id, startsInDays: 10, lastsDays: 60, ReadinessStatusConstants.Ready);
        AddAssignment(Clinician.Id, startsInDays: 20, lastsDays: 60, ReadinessStatusConstants.NotReady);
        AddAssignment(Clinician.Id, startsInDays: -20, lastsDays: 60, ReadinessStatusConstants.Ready, status: AssignmentStatusConstants.Active);
        AddAssignment(Clinician.Id, startsInDays: 90, lastsDays: 30, ReadinessStatusConstants.NotReady);
        AddAssignment(Clinician.Id, startsInDays: 5, lastsDays: 30, ReadinessStatusConstants.NotReady, status: AssignmentStatusConstants.Cancelled);

        Assert.Equal(66.7m, await Metric(InsightKeys.ReadinessRate));
    }

    [Fact]
    public async Task RevenueAtRisk_StartsAtTheLapse_WhenThatIsTheOnlyTrouble_ElseAtTheStart()
    {
        // $100 x 35 h/week = $500 a day.
        var lapsing = AddAssignment(Clinician.Id, startsInDays: 10, lastsDays: 40, ReadinessStatusConstants.AtRisk);
        context.AssignmentGap.Add(new DbEntity.AssignmentGap
        {
            AssignmentId = lapsing.Id,
            RequirementItemId = context.RequirementItem.First().Id,
            Kind = GapKindConstants.ExpiresBeforeEnd,
            LapsesOn = Now.Date.AddDays(30),
        });
        var missing = AddAssignment(Clinician.Id, startsInDays: 10, lastsDays: 10, ReadinessStatusConstants.NotReady);
        context.AssignmentGap.Add(new DbEntity.AssignmentGap { AssignmentId = missing.Id, RequirementItemId = context.RequirementItem.Last().Id, Kind = GapKindConstants.Missing });
        AddAssignment(Clinician.Id, startsInDays: 10, lastsDays: 10, ReadinessStatusConstants.Ready);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        // lapsing: lapse on day 30, ends day 50 = 20 days; missing: starts day 10, ends day 20 = 10 days.
        Assert.Equal(20 * 500m + 10 * 500m, await Metric(InsightKeys.RevenueAtRisk));

        var placements = (await Insights.AtRisk(new InsightQueryModel())).Items;
        Assert.Equal([10000m, 5000m], placements.Select(x => x.AmountAtRisk));
        Assert.Equal(LocalDate.FromDateTime(Now.Date.AddDays(30)), placements[0].LapsesOn);
        Assert.Null(placements[1].LapsesOn);
        Assert.Contains("lapses before the end", placements[0].Reason);
    }

    [Fact]
    public async Task RevenueProtected_CountsAnAssignmentOnce_WhenItWentFromAtRiskToReady()
    {
        var a = AddAssignment(Clinician.Id, startsInDays: 10, lastsDays: 20, ReadinessStatusConstants.Ready);
        foreach (var offset in new[] { -3, -2 })
            context.AssignmentReadinessEvent.Add(new DbEntity.AssignmentReadinessEvent
            {
                GapSummary = "x", AssignmentId = a.Id, FromReadiness = ReadinessStatusConstants.AtRisk, ToReadiness = ReadinessStatusConstants.Ready, OccurredTimestamp = Now.AddDays(offset),
            });
        // A flip that is not from AtRisk, and one outside the window, do not count.
        context.AssignmentReadinessEvent.Add(new DbEntity.AssignmentReadinessEvent { GapSummary = "x", AssignmentId = a.Id, FromReadiness = ReadinessStatusConstants.NotReady, ToReadiness = ReadinessStatusConstants.Ready, OccurredTimestamp = Now.AddDays(-1) });
        context.AssignmentReadinessEvent.Add(new DbEntity.AssignmentReadinessEvent { GapSummary = "x", AssignmentId = a.Id, FromReadiness = ReadinessStatusConstants.AtRisk, ToReadiness = ReadinessStatusConstants.Ready, OccurredTimestamp = Now.AddDays(-60) });
        context.SaveChanges();
        context.ChangeTracker.Clear();

        // From the start (day 10) to the end (day 30): 20 days at $500.
        Assert.Equal(10000m, await Metric(InsightKeys.RevenueProtected));
        Assert.Equal(0m, await Metric(InsightKeys.RevenueProtected, days: 1));
    }

    [Fact]
    public async Task Queue_CountsUnverifiedAndFlagged_AndTheirAge()
    {
        var old = AddCredential(Clinician.Id, status: CredentialStatusConstants.Unverified);
        var flagged = AddCredential(Clinician.Id, CredentialTypeConstants.BoardCertification, null, status: CredentialStatusConstants.Flagged);
        AddCredential(Clinician.Id, CredentialTypeConstants.DeaRegistration, null, status: CredentialStatusConstants.Verified);
        old.StatusTimestamp = Now.AddHours(-10);
        flagged.StatusTimestamp = Now.AddHours(-30);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal(2m, await Metric(InsightKeys.QueuePending));
        Assert.Equal(20m, await Metric(InsightKeys.QueueAgeMedian));
        Assert.Equal(30m, await Metric(InsightKeys.QueueAgeP90));
    }

    [Fact]
    public async Task Automation_AndThroughput_ComeFromTheVerificationsInTheWindow()
    {
        var credential = AddCredential(Clinician.Id);
        var other = AddStaff(StaffRoleConstants.Credentialer);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataStateBoard);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataStateBoard);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.Manual);
        var manual = AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.Manual);
        manual.CheckedByUserId = other.Id;
        var first = context.Verification.First(x => x.Source == VerificationSourceConstants.Manual && x.Id != manual.Id);
        first.CheckedByUserId = Admin.Id;
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.Manual, checkedAt: Now.AddDays(-100));
        context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal(50m, await Metric(InsightKeys.AutomationRate));
        // Two people did one each over 30 days (4.29 weeks): 1 / 4.29 = 0.2 a week each.
        Assert.Equal(0.2m, await Metric(InsightKeys.ThroughputPerCredentialer));

        var summary = await Insights.Summary(new InsightQueryModel());
        Assert.Equal(2, summary.Sources.Single(x => x.Count == 2 && x.Source != "Manual").Count);
    }

    [Fact]
    public async Task Packets_OpenedRate_AndTimeToFirstOpen()
    {
        var opened = new DbEntity.Packet { ClinicianId = Clinician.Id, Title = "A", TokenHash = "a", ExpiresTimestamp = Now.AddDays(30), CreatedByUserId = Admin.Id };
        var unopened = new DbEntity.Packet { ClinicianId = Clinician.Id, Title = "B", TokenHash = "b", ExpiresTimestamp = Now.AddDays(30), CreatedByUserId = Admin.Id };
        context.Packet.AddRange(opened, unopened);
        context.SaveChanges();
        Created(opened, Now.AddHours(-10));
        Created(unopened, Now.AddHours(-5));
        context.PacketAccess.Add(new DbEntity.PacketAccess { PacketId = opened.Id, AccessedTimestamp = Now.AddHours(-6) });
        context.PacketAccess.Add(new DbEntity.PacketAccess { PacketId = opened.Id, AccessedTimestamp = Now.AddHours(-1) });
        context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal(2m, await Metric(InsightKeys.PacketsSent));
        Assert.Equal(50m, await Metric(InsightKeys.PacketsOpenedRate));
        Assert.Equal(4m, await Metric(InsightKeys.PacketsTimeToFirstOpen));
    }

    [Fact]
    public async Task TimeToClear_UsesTheFirstClearance_AndTheFirstClearanceIsStampedOnce()
    {
        var credential = AddCredential(Clinician.Id, expiry: Now.AddDays(300));
        AddVerification(credential.Id, VerificationStatusConstants.Verified);
        var clinician = context.Clinician.First(x => x.Id == Clinician.Id);
        Created(clinician, Now.AddDays(-12));
        context.ChangeTracker.Clear();

        await Status.Recompute(credential.Id);
        var stamped = context.Clinician.AsNoTracking().Single(x => x.Id == Clinician.Id).FirstClearedTimestamp;
        Assert.Equal(Now, stamped);

        Now = Now.AddDays(3);
        await Status.Recompute(credential.Id);
        Assert.Equal(stamped, context.Clinician.AsNoTracking().Single(x => x.Id == Clinician.Id).FirstClearedTimestamp);

        Assert.Equal(12m, await Metric(InsightKeys.TimeToClearMedian, days: 30));
        Assert.Equal(100m, await Metric(InsightKeys.CliniciansClearedRate));
        var weeks = (await Insights.Summary(new InsightQueryModel { Days = 30 })).TimeToClearByWeek;
        Assert.Equal(1, weeks.Sum(x => x.Count));
    }

    [Fact]
    public async Task NotClearedWhileAnyCredentialIsUnverified()
    {
        var good = AddCredential(Clinician.Id, expiry: Now.AddDays(300));
        AddVerification(good.Id, VerificationStatusConstants.Verified);
        AddCredential(Clinician.Id, CredentialTypeConstants.BoardCertification, null);
        await Status.Recompute(good.Id);

        Assert.Null(context.Clinician.AsNoTracking().Single(x => x.Id == Clinician.Id).FirstClearedTimestamp);
        Assert.Equal(0m, await Metric(InsightKeys.CliniciansClearedRate));
    }

    [Fact]
    public async Task Alerts_Messages_AndExclusionHits()
    {
        var raised = new DbEntity.Alert { ClinicianId = Clinician.Id, Type = AlertTypeConstants.Expired, Message = "x", DedupeKey = "a", RaisedTimestamp = Now.AddHours(-9), AcknowledgedTimestamp = Now.AddHours(-3) };
        var open = new DbEntity.Alert { ClinicianId = Clinician.Id, Type = AlertTypeConstants.Expired, Message = "y", DedupeKey = "b", RaisedTimestamp = Now.AddHours(-2) };
        context.Alert.AddRange(raised, open);
        foreach (var status in new[] { MessageStatusConstants.Delivered, MessageStatusConstants.Delivered, MessageStatusConstants.Bounced, MessageStatusConstants.OptedOut })
            context.Message.Add(new DbEntity.Message
            {
                Channel = MessageChannelConstants.Email, Kind = MessageKindConstants.Custom, ClinicianId = Clinician.Id, ToAddress = "a@b.c", Body = "b", TemplateKey = "t",
                Status = status, QueuedTimestamp = Now.AddHours(-1), SendAfterTimestamp = Now.AddHours(-1),
            });
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ListName = "OIG LEIE", ClinicianId = Clinician.Id, Outcome = ExclusionOutcomeConstants.Clear, CheckedTimestamp = Now.AddDays(-5) });
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ListName = "OIG LEIE", ClinicianId = Clinician.Id, Outcome = ExclusionOutcomeConstants.Listed, CheckedTimestamp = Now.AddDays(-1) });
        context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal(1m, await Metric(InsightKeys.AlertsOpen));
        Assert.Equal(6m, await Metric(InsightKeys.AlertsTimeToAck));
        Assert.Equal(66.7m, await Metric(InsightKeys.MessagesDeliveredRate));
        Assert.Equal(1m, await Metric(InsightKeys.ExclusionHitsOpen));
    }

    [Fact]
    public async Task ABrandFilter_NarrowsEveryFigure_AndTheBrandBreakdownStaysAcrossBrands()
    {
        var other = new DbEntity.Brand { Name = "Other Brand" };
        context.Brand.Add(other);
        context.SaveChanges();
        var theirs = AddClinician();
        theirs.BrandId = other.Id;
        context.SaveChanges();
        AddAssignment(Clinician.Id, 10, 30, ReadinessStatusConstants.Ready);
        AddAssignment(theirs.Id, 10, 30, ReadinessStatusConstants.NotReady);

        Assert.Equal(50m, await Metric(InsightKeys.ReadinessRate));
        Assert.Equal(100m, await Metric(InsightKeys.ReadinessRate, brandId: Brand.Id));
        Assert.Equal(0m, await Metric(InsightKeys.ReadinessRate, brandId: other.Id));

        var summary = await Insights.Summary(new InsightQueryModel { BrandId = Brand.Id });
        Assert.Equal(2, summary.ReadinessByBrand.Count);
    }

    [Fact]
    public async Task APeriodFigureComesWithTheWindowBefore_AndAPointInTimeFigureDoesNot()
    {
        var credential = AddCredential(Clinician.Id);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataStateBoard, checkedAt: Now.AddDays(-40));
        AddVerification(credential.Id, VerificationStatusConstants.Verified, VerificationSourceConstants.Manual, checkedAt: Now.AddDays(-10));

        var summary = await Insights.Summary(new InsightQueryModel { Days = 30 });
        var automation = summary.Metrics.Single(x => x.Key == InsightKeys.AutomationRate);
        Assert.Equal(0m, automation.Value);
        Assert.Equal(100m, automation.PreviousValue);
        Assert.Null(summary.Metrics.Single(x => x.Key == InsightKeys.QueuePending).PreviousValue);
        Assert.Equal(LocalDate.FromDateTime(Now.Date), summary.To);
        Assert.Equal(LocalDate.FromDateTime(Now.Date.AddDays(-29)), summary.From);
    }

    [Fact]
    public async Task EveryMetricHasALink_AndADirection()
    {
        var summary = await Insights.Summary(new InsightQueryModel());
        Assert.All(summary.Metrics, m =>
        {
            Assert.NotNull(m.LinkPath);
            Assert.Contains(m.GoodDirection, new[] { "Up", "Down", "None" });
        });
        Assert.Equal(InsightKeys.All.OrderBy(x => x), summary.Metrics.Select(x => x.Key).OrderBy(x => x));
    }

    [Fact]
    public void TheExecutiveSeat_ReadsInsightsAndRates_AndChangesNothing()
    {
        var permissions = Core.Features.Auth.Utilities.RolePermissions.For(StaffRoleConstants.Executive);
        Assert.Contains(PermissionConstants.InsightsView, permissions);
        Assert.Contains(PermissionConstants.AssignmentRates, permissions);
        Assert.Contains(PermissionConstants.AssignmentView, permissions);
        Assert.DoesNotContain(PermissionConstants.AssignmentEdit, permissions);
        Assert.DoesNotContain(PermissionConstants.ClinicianEdit, permissions);
        Assert.DoesNotContain(PermissionConstants.VerificationPerform, permissions);
        Assert.DoesNotContain(PermissionConstants.InsightsView, Core.Features.Auth.Utilities.RolePermissions.For(StaffRoleConstants.Credentialer));
    }

    [Fact]
    public async Task CaptureSnapshots_WritesOverallAndPerBrandRows_OncePerDay_SkippingFiguresWithNoData()
    {
        AddAssignment(Clinician.Id, 10, 30, ReadinessStatusConstants.Ready);
        var other = new DbEntity.Brand { Name = "Second" };
        context.Brand.Add(other);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        var written = await Insights.CaptureSnapshots();
        Assert.True(written > 0);
        Assert.Equal(0, await Insights.CaptureSnapshots());

        var rows = context.MetricSnapshot.AsNoTracking().ToList();
        Assert.Equal(written, rows.Count);
        Assert.Equal(Now.Date, rows.Select(x => x.SnapshotDate).Distinct().Single());
        Assert.Equal(100m, rows.Single(x => x.MetricKey == InsightKeys.ReadinessRate && x.BrandId == null).Value);
        Assert.Equal(100m, rows.Single(x => x.MetricKey == InsightKeys.ReadinessRate && x.BrandId == Brand.Id).Value);
        // The second brand has no assignments, so it has no readiness reading, but it does have a (zero) queue.
        Assert.DoesNotContain(rows, x => x.MetricKey == InsightKeys.ReadinessRate && x.BrandId == other.Id);
        Assert.Contains(rows, x => x.MetricKey == InsightKeys.QueuePending && x.BrandId == other.Id && x.Value == 0m);

        Now = Now.AddDays(1);
        Assert.True(await Insights.CaptureSnapshots() > 0);
    }

    [Fact]
    public async Task Trend_ReturnsTheDailyReadings_OldestFirst_ForTheAskedBrandOnly()
    {
        foreach (var offset in new[] { -3, -1, -20, -90 })
            context.MetricSnapshot.Add(new DbEntity.MetricSnapshot { SnapshotDate = Now.Date.AddDays(offset), MetricKey = InsightKeys.QueuePending, Value = 100 + offset });
        context.MetricSnapshot.Add(new DbEntity.MetricSnapshot { SnapshotDate = Now.Date.AddDays(-1), MetricKey = InsightKeys.QueuePending, BrandId = Brand.Id, Value = 999 });
        context.SaveChanges();

        var overall = await Insights.Trend(new InsightTrendQueryModel { Key = InsightKeys.QueuePending, Weeks = 4 });

        Assert.Equal([80m, 97m, 99m], overall.Points.Select(x => x.Value).ToArray());
    }
}
