using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Integration;

public class IntegrationPushTests : TestBase
{
    public IntegrationPushTests(ITestOutputHelper output) : base(output)
    {
    }

    private async Task MakeDemo(params Guid[] ids)
    {
        foreach (var clinician in context.Clinician.Where(x => ids.Contains(x.Id))) clinician.IsDemo = true;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task PushNow_SendsEveryDemoClinician_CreatedFirstThenUpdated()
    {
        await MakeDemo(Clinician.Id);

        var first = await Integrations().CreatePush();
        Assert.Equal(1, first.Pushed);
        Assert.Equal(0, first.Failed);
        Now = Now.AddMinutes(1);
        var again = await Integrations().CreatePush();
        Assert.Equal(1, again.Pushed);

        var events = context.IntegrationEvent.Where(x => x.Kind == "StandingPush").OrderBy(x => x.OccurredTimestamp).ToList();
        Assert.Equal(2, events.Count);
        Assert.All(events, e => Assert.Equal(IntegrationOutcomeConstants.Succeeded, e.Outcome));
        Assert.All(events, e => Assert.Equal("Incomplete", e.Detail));
    }

    [Fact]
    public async Task ARealClinicianIsNeverSentToTheSimulatedHireHub()
    {
        var run = await Integrations().CreatePush();
        Assert.Equal(0, run.Pushed);
        Assert.Equal(1, run.Skipped);
        Assert.Empty(context.IntegrationEvent);
    }

    [Fact]
    public async Task WithSimulationOff_TheRealAdapterSendsNothing()
    {
        await MakeDemo(Clinician.Id);
        var run = await Integrations(simulate: false).CreatePush();
        Assert.Equal(0, run.Pushed);
        Assert.Equal(1, run.Skipped);
        Assert.Empty(context.IntegrationEvent);
    }

    [Fact]
    public async Task TheSweep_PushesEveryoneOnce_ThenOnlyWhatChanged()
    {
        var second = AddClinician();
        await MakeDemo(Clinician.Id, second.Id);
        var credential = AddCredential(Clinician.Id, status: CredentialStatusConstants.Verified);
        context.ChangeTracker.Clear();

        Assert.Equal(2, (await Integrations().RunStandingPush(true)).Pushed);
        Now = Now.AddMinutes(15);
        Assert.Equal(0, (await Integrations().RunStandingPush(true)).Pushed);

        Now = Now.AddMinutes(15);
        var row = context.Credential.Single(x => x.Id == credential.Id);
        row.Status = CredentialStatusConstants.Expired;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        Assert.Equal(1, (await Integrations().RunStandingPush(true)).Pushed);
        var last = context.IntegrationEvent.Where(x => x.ClinicianId == Clinician.Id && x.Kind == "StandingPush").OrderByDescending(x => x.OccurredTimestamp).First();
        Assert.Equal("Blocked", last.Detail);
    }

    [Fact]
    public async Task TheSweepDoesNothingWhileThePushIsSwitchedOff_ButPushNowStillWorks()
    {
        await MakeDemo(Clinician.Id);
        Assert.Equal(0, (await Integrations(pushEnabled: false).RunStandingPush(true)).Pushed);
        Assert.Equal(1, (await Integrations(pushEnabled: false).CreatePush()).Pushed);
    }

    [Fact]
    public async Task OnlyAnAdminCanPushNow()
    {
        await MakeDemo(Clinician.Id);
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Integrations().CreatePush());
    }

    [Fact]
    public async Task TheCardShowsConnectedActivityAndRecentFailures()
    {
        await MakeDemo(Clinician.Id);
        await Integrations().CreatePush();
        context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
        {
            Service = "HireHub", Kind = "StandingPush", Outcome = IntegrationOutcomeConstants.Failed, Message = "rate_limit_exceeded", OccurredTimestamp = Now,
        });
        await context.SaveChangesAsync();

        var status = await Integrations().GetStatus();
        var card = status.Cards!.Single(x => x.Service == "HireHub");
        Assert.True(card.Connected);
        Assert.Equal(1, card.ItemsLast7Days);
        Assert.Equal(1, card.FailuresLast7Days);
        Assert.Equal("rate_limit_exceeded", card.RecentErrors!.Single().Message);
        Assert.NotNull(card.LastActivityTimestamp);

        var forClinician = await Integrations().GetForClinician(Clinician.Id);
        Assert.True(forClinician.InHirehub);
        Assert.Equal("Incomplete", forClinician.Standing);
    }

    [Fact]
    public async Task TheMonitoringSweepRunsThePush()
    {
        await MakeDemo(Clinician.Id);
        var sweeps = new MonitoringSweeps(serviceConfiguration, Status, Alerts, Exclusions, Verification(), npiData, notifications, Outbox, messaging, Readiness,
            new Core.Features.Insight.Services.InsightService(serviceConfiguration), NursysGateway(), Screening(), Integrations(), Vms());
        Assert.Equal(1, await sweeps.RunIntegrationPushSweep());
    }
}
