namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Assignment;

public class AssignmentReadinessServiceTests : TestBase
{
    public AssignmentReadinessServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    /// <summary>Dana's case: an ICU assignment in Texas that needs a license, BLS and ACLS.</summary>
    private (DbEntity.Assignment Assignment, DbEntity.Credential License, DbEntity.RequirementSet Set) IcuAssignment(int startsInDays = 30, int lastsDays = 90)
    {
        var facility = AddFacility("TX", "Memorial");
        var set = AddRequirementSet(facility.Id,
            Req(CredentialTypeConstants.StateLicense),
            Req(CredentialTypeConstants.LifeSupportCertificate, "BLS"),
            Req(CredentialTypeConstants.LifeSupportCertificate, "ACLS"));

        var license = AddCredential(Clinician.Id, expiry: Now.AddDays(startsInDays + 20), status: CredentialStatusConstants.Verified);
        AddCredential(Clinician.Id, CredentialTypeConstants.LifeSupportCertificate, null, expiry: Now.AddDays(500), status: CredentialStatusConstants.Verified, subType: "BLS");

        var assignment = new DbEntity.Assignment
        {
            ClinicianId = Clinician.Id,
            FacilityId = facility.Id,
            RequirementSetId = set.Id,
            StartDate = Now.AddDays(startsInDays),
            EndDate = Now.AddDays(startsInDays + lastsDays),
        };
        context.Assignment.Add(assignment);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return (assignment, license, set);
    }

    [Fact]
    public async Task Recompute_MissingAclsAndALicenseThatLapses_IsNotReady_WithBothGapsRecorded()
    {
        var (assignment, license, _) = IcuAssignment();

        var readiness = await Readiness.Recompute(assignment.Id);

        Assert.Equal(ReadinessStatusConstants.NotReady, readiness);
        var gaps = await context.AssignmentGap.AsNoTracking().ToListAsync();
        Assert.Equal(2, gaps.Count);
        Assert.Contains(gaps, x => x.Kind == GapKindConstants.Missing && x.CredentialId is null);
        Assert.Contains(gaps, x => x.Kind == GapKindConstants.ExpiresBeforeEnd && x.CredentialId == license.Id && x.LapsesOn == license.ExpiryDate);
    }

    [Fact]
    public async Task FixingBothGaps_FlipsTheAssignmentToReady_AndSetsTheClearedTime()
    {
        var (assignment, license, _) = IcuAssignment();
        await Readiness.Recompute(assignment.Id);

        // The license is renewed (through the credential status path) and an ACLS arrives, verified.
        var tracked = await context.Credential.SingleAsync(x => x.Id == license.Id);
        tracked.ExpiryDate = Now.AddDays(600);
        var acls = AddCredential(Clinician.Id, CredentialTypeConstants.LifeSupportCertificate, null, expiry: Now.AddDays(500), subType: "ACLS");
        AddVerification(acls.Id, VerificationStatusConstants.Verified);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        await Status.Recompute(acls.Id);

        var stored = await context.Assignment.AsNoTracking().SingleAsync();
        Assert.Equal(ReadinessStatusConstants.Ready, stored.ReadinessStatus);
        Assert.NotNull(stored.ClearedTimestamp);
        Assert.Empty(context.AssignmentGap);
    }

    [Fact]
    public async Task EachChangeOfReadiness_WritesOneEvent_AndNoChangeWritesNone()
    {
        var (assignment, _, _) = IcuAssignment();

        await Readiness.Recompute(assignment.Id);
        await Readiness.Recompute(assignment.Id);

        var events = await context.AssignmentReadinessEvent.AsNoTracking().ToListAsync();
        var only = Assert.Single(events);
        Assert.Equal(ReadinessStatusConstants.Unknown, only.FromReadiness);
        Assert.Equal(ReadinessStatusConstants.NotReady, only.ToReadiness);
        Assert.Contains("not on file", only.GapSummary);
    }

    [Fact]
    public async Task ExpiresBeforeEnd_RaisesOneAlertPerCredentialPerAssignment_NoMatterHowOftenItRuns()
    {
        var (assignment, license, _) = IcuAssignment();

        await Readiness.Recompute(assignment.Id);
        await Readiness.Recompute(assignment.Id);

        var alert = await context.Alert.AsNoTracking().SingleAsync(x => x.Type == AlertTypeConstants.ExpiresBeforeAssignmentEnd);
        Assert.Equal(license.Id, alert.CredentialId);
        Assert.Contains("before the Memorial assignment ends", alert.Message);
    }

    [Fact]
    public async Task NotReady_RaisesAnAlertAtFourteenAndThreeDaysBeforeTheStart_Once_Each()
    {
        var (assignment, _, _) = IcuAssignment(startsInDays: 20);

        await Readiness.Recompute(assignment.Id);
        Assert.Empty(context.Alert.Where(x => x.Type == AlertTypeConstants.AssignmentNotReady));

        Now = Now.AddDays(7);
        await Readiness.Recompute(assignment.Id);
        await Readiness.Recompute(assignment.Id);
        Assert.Single(context.Alert.Where(x => x.Type == AlertTypeConstants.AssignmentNotReady));

        Now = Now.AddDays(10);
        await Readiness.Recompute(assignment.Id);
        Assert.Equal(2, context.Alert.Count(x => x.Type == AlertTypeConstants.AssignmentNotReady));
    }

    [Fact]
    public async Task ACancelledAssignment_HasNoGapsAndKeepsItsReadiness()
    {
        var (assignment, _, _) = IcuAssignment();
        await Readiness.Recompute(assignment.Id);

        var tracked = await context.Assignment.SingleAsync();
        tracked.Status = AssignmentStatusConstants.Cancelled;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var readiness = await Readiness.Recompute(assignment.Id);

        Assert.Equal(ReadinessStatusConstants.NotReady, readiness);
        Assert.Empty(context.AssignmentGap);
    }

    [Fact]
    public async Task RecomputeAll_ChecksEveryOpenAssignment_AndTimePassingChangesTheAnswer()
    {
        var (assignment, _, _) = IcuAssignment(startsInDays: 40);
        var facility = await context.Facility.AsNoTracking().SingleAsync();
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.TbTest, verified: true));
        var unverified = AddCredential(Clinician.Id, CredentialTypeConstants.TbTest, null, expiry: Now.AddDays(300));
        var second = new DbEntity.Assignment { ClinicianId = Clinician.Id, FacilityId = facility.Id, RequirementSetId = set.Id, StartDate = Now.AddDays(40), EndDate = Now.AddDays(100) };
        context.Assignment.Add(second);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        Assert.Equal(2, await Readiness.RecomputeAll());
        Assert.Equal(ReadinessStatusConstants.NotReady, (await context.Assignment.AsNoTracking().SingleAsync(x => x.Id == second.Id)).ReadinessStatus);

        Now = Now.AddDays(30);
        await Readiness.RecomputeAll();

        Assert.Equal(ReadinessStatusConstants.AtRisk, (await context.Assignment.AsNoTracking().SingleAsync(x => x.Id == second.Id)).ReadinessStatus);
        Assert.NotEqual(Guid.Empty, unverified.Id);
        Assert.NotEqual(Guid.Empty, assignment.Id);
    }

    [Fact]
    public async Task DeletingACredential_ThroughTheService_MakesTheRequirementMissingAgain()
    {
        var (assignment, license, _) = IcuAssignment();
        await Readiness.Recompute(assignment.Id);

        var credentials = new Core.Features.Credential.Services.CredentialService(serviceConfiguration, Status, Readiness, HealthAccess);
        await credentials.Delete(license.Id);

        Assert.Equal(2, context.AssignmentGap.Count(x => x.Kind == GapKindConstants.Missing));
    }

    [Fact]
    public async Task EditingARequirementSet_RecomputesItsAssignments()
    {
        var (assignment, _, set) = IcuAssignment();
        await Readiness.Recompute(assignment.Id);
        context.ChangeTracker.Clear();

        var sets = new Core.Features.RequirementSet.Services.RequirementSetService(serviceConfiguration, Readiness);
        var current = await sets.Get(set.Id);
        await sets.Update(new Core.Features.RequirementSet.Models.UpdateRequirementSetModel
        {
            RequirementSetId = set.Id,
            Name = current.Name,
            Items = current.Items
                .Where(x => x.SubType != "ACLS")
                .Select(x => new Core.Features.RequirementSet.Models.RequirementItemInputModel
                {
                    RequirementItemId = x.RequirementItemId,
                    CredentialType = x.CredentialType,
                    SubType = x.SubType,
                })
                .ToList(),
        });

        var stored = await context.Assignment.AsNoTracking().SingleAsync();
        Assert.Equal(ReadinessStatusConstants.AtRisk, stored.ReadinessStatus);
        Assert.Single(context.AssignmentGap);
    }
}
