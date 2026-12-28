using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Models;
using Nullref.CredentialVault.Integrations.Vms.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Vms;

public class VmsTests : TestBase
{
    public VmsTests(ITestOutputHelper output) : base(output)
    {
    }

    private AssignmentService Assignments => new(serviceConfiguration, Readiness, notifications,
        new Core.Features.Packet.Services.PacketService(serviceConfiguration, new InMemoryDocumentStore(), Exports, new Nullref.CredentialVault.Infrastructure.Reports.QuestPdfRenderer(), reportSettings));

    /// <summary>A Ready assignment (verified license on file) at a facility with a vendor management system.</summary>
    private async Task<Guid> ReadyAssignment(string? code = "VMS-OK-01", VmsKindConstants kind = VmsKindConstants.Generic, bool demo = true, bool verified = true)
    {
        var clinician = context.Clinician.Single(x => x.Id == Clinician.Id);
        clinician.IsDemo = demo;
        var facility = AddFacility("TX", "Memorial");
        facility.VmsKind = kind;
        facility.VmsFacilityCode = code;
        context.Facility.Update(facility);
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.StateLicense));
        await context.SaveChangesAsync();
        var license = AddCredential(Clinician.Id, expiry: Now.AddDays(400), status: verified ? CredentialStatusConstants.Verified : CredentialStatusConstants.Unverified);
        if (verified) AddVerification(license.Id, VerificationStatusConstants.Verified);
        context.ChangeTracker.Clear();

        var created = await Assignments.Create(new CreateAssignmentModel
        {
            ClinicianId = Clinician.Id, FacilityId = facility.Id, RequirementSetId = set.Id, Unit = "ICU",
            StartDate = LocalDate.FromDateTime(Now.AddDays(21)), EndDate = LocalDate.FromDateTime(Now.AddDays(112)),
        });
        context.ChangeTracker.Clear();
        return created.AssignmentId;
    }

    [Fact]
    public async Task ASubmission_IsSubmitted_ThenAcceptedAfterAbout30Seconds()
    {
        var id = await ReadyAssignment();

        var submitted = await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id });
        Assert.Equal(VmsStatusConstants.Submitted, submitted.Status);
        Assert.StartsWith("SIM-VMS-", submitted.Reference);
        Assert.Equal("VMS-OK-01", submitted.FacilityCode);

        Now = Now.AddSeconds(10);
        Assert.Equal(0, await Vms().Advance());

        Now = Now.AddSeconds(25);
        Assert.Equal(1, await Vms().Advance());
        var after = (await Vms().GetForAssignment(id)).Items!.Single();
        Assert.Equal(VmsStatusConstants.Accepted, after.Status);
        Assert.Equal([VmsStatusConstants.Submitted, VmsStatusConstants.Accepted], after.History!.Select(h => h.Status).ToArray());
        Assert.Equal(2, context.IntegrationEvent.Count(x => x.Service == "Vms"));
    }

    [Fact]
    public async Task TheNeedsInfoFacility_AsksForSomethingMore_AndCanBeSubmittedAgain()
    {
        var id = await ReadyAssignment(code: SimulatedVmsConnector.NeedsInfoFacilityCode);
        await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id });
        Now = Now.AddSeconds(40);
        await Vms().Advance();

        var row = (await Vms().GetForAssignment(id)).Items!.Single();
        Assert.Equal(VmsStatusConstants.NeedsInfo, row.Status);
        Assert.Equal(SimulatedVmsConnector.NeedsInfoNote, row.Note);

        var again = await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id });
        Assert.Equal(VmsStatusConstants.Submitted, again.Status);
        Assert.Equal(2, (await Vms().GetForAssignment(id)).Items!.Count);
    }

    [Fact]
    public async Task ALiveSubmission_CannotBeSentTwice()
    {
        var id = await ReadyAssignment();
        await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id });
        await Assert.ThrowsAsync<EntityExistsException>(() => Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id }));
    }

    [Fact]
    public async Task OnlyAReadyAssignmentAtAFacilityWithASystemAndACodeIsSubmitted()
    {
        await Assert.ThrowsAsync<RequestValidationException>(async () => await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = await ReadyAssignment(verified: false) }));
        await Assert.ThrowsAsync<RequestValidationException>(async () => await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = await ReadyAssignment(kind: VmsKindConstants.None) }));
        await Assert.ThrowsAsync<RequestValidationException>(async () => await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = await ReadyAssignment(code: null) }));
        Assert.Empty(context.VmsSubmission);
    }

    [Fact]
    public async Task ARealClinicianIsNeverSubmittedToTheSimulatedSystem_AndWithSimulationOffNothingIsSent()
    {
        var real = await ReadyAssignment(demo: false);
        await Assert.ThrowsAsync<RequestValidationException>(() => Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = real }));
        Assert.Empty(context.VmsSubmission);
        Assert.Empty(context.Packet);
    }

    [Fact]
    public async Task OnlyWritersSubmit_AnyStaffCanRead()
    {
        var id = await ReadyAssignment();
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id }));
        Assert.Empty((await Vms().GetForAssignment(id)).Items!);
    }

    [Fact]
    public async Task TheStatusCardCountsSubmissionsAndTheMonitoringSweepAdvancesThem()
    {
        var id = await ReadyAssignment();
        await Vms().CreateSubmission(new SubmitVmsModel { AssignmentId = id });
        Now = Now.AddSeconds(40);
        var sweeps = new Core.RecurringJobs.MonitoringSweeps(serviceConfiguration, Status, Alerts, Exclusions, Verification(), npiData, notifications, Outbox, messaging, Readiness,
            new Core.Features.Insight.Services.InsightService(serviceConfiguration), NursysGateway(), Screening(), Integrations(), Vms());
        Assert.Equal(1, await sweeps.RunVmsSweep());

        var card = (await Integrations().GetStatus()).Cards!.Single(x => x.Service == "Vms");
        Assert.True(card.Connected);
        Assert.Equal(2, card.ItemsLast7Days);
    }
}
