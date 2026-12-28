using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Assignment;

public class AssignmentServiceTests : TestBase
{
    public AssignmentServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private AssignmentService Assignments => new(serviceConfiguration, Readiness, notifications, new PacketService(serviceConfiguration, new InMemoryDocumentStore(), Exports, new Nullref.CredentialVault.Infrastructure.Reports.QuestPdfRenderer(), reportSettings));

    private (DbEntity.Facility Facility, DbEntity.RequirementSet Set) Setup()
    {
        var facility = AddFacility("TX", "Memorial");
        var set = AddRequirementSet(facility.Id,
            Req(CredentialTypeConstants.StateLicense),
            Req(CredentialTypeConstants.LifeSupportCertificate, "ACLS"));
        context.ChangeTracker.Clear();
        return (facility, set);
    }

    private CreateAssignmentModel NewAssignment(DbEntity.Facility facility, DbEntity.RequirementSet set, decimal? rate = null)
        => new()
        {
            ClinicianId = Clinician.Id,
            FacilityId = facility.Id,
            RequirementSetId = set.Id,
            Unit = "ICU",
            StartDate = LocalDate.FromDateTime(Now.AddDays(21)),
            EndDate = LocalDate.FromDateTime(Now.AddDays(21 + 91)),
            BillRateHourly = rate,
            HoursPerWeek = rate is null ? null : 36,
        };

    [Fact]
    public async Task Create_WorksOutReadinessAtOnce_AndShowsTheChecklist()
    {
        var (facility, set) = Setup();
        AddCredential(Clinician.Id, expiry: Now.AddDays(25), status: CredentialStatusConstants.Verified);

        var created = await Assignments.Create(NewAssignment(facility, set));

        Assert.Equal(ReadinessStatusConstants.NotReady, created.ReadinessStatus);
        Assert.Equal(2, created.GapCount);
        Assert.Equal(AssignmentStatusConstants.Pending, created.Status);
        Assert.Equal("Memorial", created.FacilityName);
        Assert.Equal(["License", "Missing"], created.Checklist.Select(x => x.Gap == GapKindConstants.ExpiresBeforeEnd ? "License" : x.Gap!.Value.ToString()));
        Assert.Contains("not on file", created.Checklist.Single(x => x.SubType == "ACLS").GapText);
    }

    [Fact]
    public async Task Create_ASetFromAnotherFacility_IsRefused_ButALibrarySetIsFine()
    {
        var (facility, _) = Setup();
        var other = AddFacility("OK", "Other");
        var foreign = AddRequirementSet(other.Id, Req(CredentialTypeConstants.TbTest));
        var library = AddRequirementSet(null, Req(CredentialTypeConstants.TbTest));
        context.ChangeTracker.Clear();

        await Assert.ThrowsAsync<RequestValidationException>(() => Assignments.Create(NewAssignment(facility, foreign)));
        var created = await Assignments.Create(NewAssignment(facility, library));
        Assert.Equal(library.Id, created.RequirementSetId);
    }

    [Fact]
    public async Task Create_EndBeforeStart_IsRefused()
    {
        var (facility, set) = Setup();
        var model = NewAssignment(facility, set);
        model.EndDate = model.StartDate.PlusDays(-1);

        await Assert.ThrowsAsync<RequestValidationException>(() => Assignments.Create(model));
    }

    [Fact]
    public async Task Rates_AreStoredAndShownToAnAdminOnly()
    {
        var (facility, set) = Setup();
        var created = await Assignments.Create(NewAssignment(facility, set, rate: 92.5m));
        Assert.Equal(92.5m, created.BillRateHourly);
        Assert.Equal(36m, created.HoursPerWeek);

        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);
        var seen = await Assignments.Get(created.AssignmentId);
        Assert.Null(seen.BillRateHourly);
        Assert.Null(seen.HoursPerWeek);

        var update = new UpdateAssignmentModel
        {
            AssignmentId = created.AssignmentId, RequirementSetId = set.Id, StartDate = created.StartDate, EndDate = created.EndDate,
            Status = AssignmentStatusConstants.Submitted, BillRateHourly = 1m, HoursPerWeek = 1m,
        };
        await Assignments.Update(update);

        SignInAs(Admin.Id);
        var after = await Assignments.Get(created.AssignmentId);
        Assert.Equal(92.5m, after.BillRateHourly);
        Assert.Equal(AssignmentStatusConstants.Submitted, after.Status);
    }

    [Fact]
    public async Task Create_AsARecruiter_DropsTheRatesTheyCouldNotSee()
    {
        var (facility, set) = Setup();
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);

        await Assignments.Create(NewAssignment(facility, set, rate: 80m));

        var stored = await context.Assignment.AsNoTracking().SingleAsync();
        Assert.Null(stored.BillRateHourly);
    }

    [Fact]
    public async Task Update_Cancelling_ClearsTheGaps_AndAfterwardsTheAssignmentCannotBeChanged()
    {
        var (facility, set) = Setup();
        var created = await Assignments.Create(NewAssignment(facility, set));

        var cancelled = await Assignments.Update(new UpdateAssignmentModel
        {
            AssignmentId = created.AssignmentId, RequirementSetId = set.Id, StartDate = created.StartDate, EndDate = created.EndDate, Status = AssignmentStatusConstants.Cancelled,
        });

        Assert.Equal(AssignmentStatusConstants.Cancelled, cancelled.Status);
        Assert.Equal(0, cancelled.GapCount);
        await Assert.ThrowsAsync<RequestValidationException>(() => Assignments.Update(new UpdateAssignmentModel
        {
            AssignmentId = created.AssignmentId, RequirementSetId = set.Id, StartDate = created.StartDate, EndDate = created.EndDate, Status = AssignmentStatusConstants.Active,
        }));
    }

    [Fact]
    public async Task List_FiltersByReadinessAndStartWindow_AndCanCarryTheChecklist()
    {
        var (facility, set) = Setup();
        var soon = NewAssignment(facility, set);
        soon.StartDate = LocalDate.FromDateTime(Now.AddDays(5));
        await Assignments.Create(soon);
        var later = NewAssignment(facility, set);
        later.StartDate = LocalDate.FromDateTime(Now.AddDays(60));
        later.EndDate = LocalDate.FromDateTime(Now.AddDays(150));
        await Assignments.Create(later);

        var within14 = await Assignments.Get(new AssignmentQueryModel { StartsWithinDays = 14, ReadinessFilter = [ReadinessStatusConstants.NotReady, ReadinessStatusConstants.AtRisk] });
        var all = await Assignments.Get(new AssignmentQueryModel { IncludeChecklist = true });
        var none = await Assignments.Get(new AssignmentQueryModel { ReadinessFilter = [ReadinessStatusConstants.Ready] });

        Assert.Single(within14.Items);
        Assert.Equal(2, all.Items.Count);
        Assert.All(all.Items, x => Assert.Equal(2, x.Checklist.Count));
        Assert.Empty(none.Items);
        Assert.Equal(within14.Items[0].AssignmentId, all.Items[0].AssignmentId);
    }

    [Fact]
    public async Task AClinician_SeesOnlyTheirOwnAssignments()
    {
        var (facility, set) = Setup();
        var created = await Assignments.Create(NewAssignment(facility, set));
        var other = AddClinician();

        SignInAs(Clinician.Id);
        Assert.Single((await Assignments.Get(new AssignmentQueryModel { ClinicianId = Clinician.Id, IncludeChecklist = true })).Items);
        Assert.Equal(created.AssignmentId, (await Assignments.Get(created.AssignmentId)).AssignmentId);
        await Assert.ThrowsAsync<ForbiddenException>(() => Assignments.Get(new AssignmentQueryModel { ClinicianId = other.Id }));
        await Assert.ThrowsAsync<ForbiddenException>(() => Assignments.Get(new AssignmentQueryModel()));
        await Assert.ThrowsAsync<ForbiddenException>(() => Assignments.Create(NewAssignment(facility, set)));

        SignInAs(other.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Assignments.Get(created.AssignmentId));
    }

    [Fact]
    public async Task AViewer_CanReadButNotWrite()
    {
        var (facility, set) = Setup();
        var created = await Assignments.Create(NewAssignment(facility, set));

        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);
        Assert.Single((await Assignments.Get(new AssignmentQueryModel())).Items);
        await Assert.ThrowsAsync<ForbiddenException>(() => Assignments.Create(NewAssignment(facility, set)));
        await Assert.ThrowsAsync<ForbiddenException>(() => Assignments.RequestMissing(created.AssignmentId));
    }

    [Fact]
    public async Task RequestMissing_ListsExactlyWhatIsStillNeeded()
    {
        var (facility, set) = Setup();
        AddCredential(Clinician.Id, expiry: Now.AddDays(300), status: CredentialStatusConstants.Verified);
        var created = await Assignments.Create(NewAssignment(facility, set));

        await Assignments.RequestMissing(created.AssignmentId);

        var request = Assert.Single(notifications.MissingItems);
        Assert.Equal(Clinician.Id, request.ClinicianId);
        Assert.Equal(["Life-support certificate (ACLS): not on file"], request.Items);
    }

    [Fact]
    public async Task RequestMissing_WhenNothingIsMissing_IsRefused()
    {
        var (facility, set) = Setup();
        AddCredential(Clinician.Id, expiry: Now.AddDays(300), status: CredentialStatusConstants.Verified);
        AddCredential(Clinician.Id, CredentialTypeConstants.LifeSupportCertificate, null, expiry: Now.AddDays(300), status: CredentialStatusConstants.Verified, subType: "ACLS");
        var created = await Assignments.Create(NewAssignment(facility, set));
        Assert.Equal(ReadinessStatusConstants.Ready, created.ReadinessStatus);

        await Assert.ThrowsAsync<RequestValidationException>(() => Assignments.RequestMissing(created.AssignmentId));
        Assert.Empty(notifications.MissingItems);
    }

    [Fact]
    public async Task BuildPacket_IncludesOnlyTheVerifiedCredentialsThatMeetARequirement()
    {
        var (facility, set) = Setup();
        var license = AddCredential(Clinician.Id, expiry: Now.AddDays(300), status: CredentialStatusConstants.Verified);
        AddVerification(license.Id, VerificationStatusConstants.Verified);
        AddCredential(Clinician.Id, CredentialTypeConstants.LifeSupportCertificate, null, expiry: Now.AddDays(300), subType: "ACLS");
        AddCredential(Clinician.Id, CredentialTypeConstants.SupportingDocument, null, expiry: Now.AddDays(300), status: CredentialStatusConstants.Verified);
        var created = await Assignments.Create(NewAssignment(facility, set));

        var packet = await Assignments.BuildPacket(new BuildAssignmentPacketModel { AssignmentId = created.AssignmentId });

        Assert.Equal([license.Id], packet.Packet.CredentialIds);
        Assert.StartsWith("Memorial - ", packet.Packet.Title);
        Assert.False(string.IsNullOrEmpty(packet.Token));
    }

    [Fact]
    public async Task BuildPacket_WithNothingVerified_IsRefused()
    {
        var (facility, set) = Setup();
        var created = await Assignments.Create(NewAssignment(facility, set));

        await Assert.ThrowsAsync<RequestValidationException>(() => Assignments.BuildPacket(new BuildAssignmentPacketModel { AssignmentId = created.AssignmentId }));
    }
}
