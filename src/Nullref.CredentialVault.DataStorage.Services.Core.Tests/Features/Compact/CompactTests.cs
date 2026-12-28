using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;
using Nullref.CredentialVault.Integrations.Licensing.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Compact;

public class CompactTests : TestBase
{
    public CompactTests(ITestOutputHelper output) : base(output)
    {
    }

    private Core.Features.Credential.Services.CredentialService Credentials => new(serviceConfiguration, Status, Readiness, HealthAccess);

    private static CredentialFacts Facts(string? state, bool multistate)
        => new(Guid.NewGuid(), CredentialTypeConstants.StateLicense, null, state, CredentialStatusConstants.Verified, null, null, multistate);

    private async Task<IReadOnlySet<string>> Implemented() => await CompactRules.ImplementedStates(context.CompactJurisdiction);

    private void MakeNurse(string profession = "Registered Nurse")
    {
        Clinician.Profession = profession;
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task TheMemberList_HasFortyThreeStates_FortyOfThemImplemented()
    {
        Assert.Equal(43, await context.CompactJurisdiction.CountAsync());
        var implemented = await Implemented();
        Assert.Equal(40, implemented.Count);
        Assert.DoesNotContain("MA", implemented);
        Assert.Contains("TX", implemented);
    }

    [Fact]
    public async Task Matcher_NeedsAMultistateLicense_AndBothStatesImplemented()
    {
        var implemented = await Implemented();

        Assert.True(CompactRules.Matcher(implemented, "FL")(Facts("TX", true)));
        Assert.False(CompactRules.Matcher(implemented, "FL")(Facts("TX", false)));
        Assert.False(CompactRules.Matcher(implemented, "CA")(Facts("TX", true)));
        Assert.False(CompactRules.Matcher(implemented, "FL")(Facts("MA", true)));
        Assert.False(CompactRules.Matcher(implemented, "MA")(Facts("TX", true)));
    }

    [Fact]
    public void MatchNote_NamesTheHomeState_OnlyWhenItIsAnotherState()
    {
        Assert.Equal("Multistate (compact) license from TX", CompactRules.MatchNote(Facts("tx", true), "FL"));
        Assert.Null(CompactRules.MatchNote(Facts("TX", true), "TX"));
        Assert.Null(CompactRules.MatchNote(Facts("TX", false), "FL"));
        Assert.Null(CompactRules.MatchNote(null, "FL"));
    }

    [Fact]
    public async Task TheEndpointService_ListsEveryRow_ForAnySignedInUser()
    {
        SignInAs(Clinician.Id);

        var list = await new CompactJurisdictionService(serviceConfiguration).Get();

        Assert.Equal(43, list.Items.Count);
        Assert.Contains(list.Items, x => x.StateCode == "MA" && x.ImplementationStatus == CompactImplementationConstants.NotYetImplemented);
    }

    [Fact]
    public async Task ATexasMultistateLicense_MeetsAFloridaLicenseLine_ButASingleStateOneDoesNot()
    {
        MakeNurse();
        var facility = AddFacility("FL", "Gulf General");
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.StateLicense, compact: true));
        var license = AddCredential(Clinician.Id, state: "TX", expiry: Now.AddDays(400), status: CredentialStatusConstants.Verified, subType: "RN");
        var assignment = new DbEntity.Assignment { ClinicianId = Clinician.Id, FacilityId = facility.Id, RequirementSetId = set.Id, StartDate = Now.AddDays(30), EndDate = Now.AddDays(120) };
        context.Assignment.Add(assignment);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal(ReadinessStatusConstants.NotReady, await Readiness.Recompute(assignment.Id));

        var tracked = await context.Credential.SingleAsync(x => x.Id == license.Id);
        tracked.IsMultistate = true;
        tracked.CompactJurisdiction = "TX";
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        Assert.Equal(ReadinessStatusConstants.Ready, await Readiness.Recompute(assignment.Id));
        Assert.Empty(context.AssignmentGap);
    }

    [Fact]
    public async Task ALineThatDoesNotAcceptTheCompact_StillWantsTheStateLicense()
    {
        MakeNurse();
        var facility = AddFacility("FL");
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.StateLicense, compact: false));
        var license = AddCredential(Clinician.Id, state: "TX", expiry: Now.AddDays(400), status: CredentialStatusConstants.Verified, subType: "RN");
        var tracked = await context.Credential.SingleAsync(x => x.Id == license.Id);
        tracked.IsMultistate = true;
        await context.SaveChangesAsync();
        var assignment = new DbEntity.Assignment { ClinicianId = Clinician.Id, FacilityId = facility.Id, RequirementSetId = set.Id, StartDate = Now.AddDays(30), EndDate = Now.AddDays(120) };
        context.Assignment.Add(assignment);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal(ReadinessStatusConstants.NotReady, await Readiness.Recompute(assignment.Id));
    }

    private Task<CredentialModel> Create(string? state, bool multistate, string? subType = "RN")
        => Credentials.Create(new CreateCredentialModel
        {
            ClinicianId = Clinician.Id,
            Type = CredentialTypeConstants.StateLicense,
            SubType = subType,
            IssuingState = state,
            Number = "RN100200",
            IsMultistate = multistate,
        });

    [Fact]
    public async Task Create_AMultistateNurseLicenseFromACompactState_IsKept_WithItsHomeState()
    {
        MakeNurse();

        var created = await Create("tx", true);

        Assert.True(created.IsMultistate);
        Assert.Equal("TX", created.CompactJurisdiction);
    }

    [Fact]
    public async Task Create_MultistateFromAStateNotYetInTheCompact_IsRefused()
    {
        MakeNurse();

        await Assert.ThrowsAnyAsync<Exception>(() => Create("MA", true));
        Assert.Empty(context.Credential);
    }

    [Fact]
    public async Task Create_MultistateOnAPhysicianLicense_IsRefused()
    {
        MakeNurse("Physician");

        await Assert.ThrowsAnyAsync<Exception>(() => Create("TX", true, subType: null));
    }

    [Fact]
    public async Task Update_TurningTheFlagOff_ClearsTheHomeState()
    {
        MakeNurse();
        var created = await Create("TX", true);

        var updated = await Credentials.Update(new UpdateCredentialModel
        {
            CredentialId = created.CredentialId,
            SubType = "RN",
            IssuingState = "TX",
            Number = "RN100200",
            IsMultistate = false,
        });

        Assert.False(updated.IsMultistate);
        Assert.Null(updated.CompactJurisdiction);
    }

    [Fact]
    public async Task ANursysAnswerOfMultistate_IsStoredOnTheCredential()
    {
        MakeNurse();
        Clinician.IsDemo = true;
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var license = AddCredential(Clinician.Id, state: "TX", number: "RN123456", expiry: new DateTime(2028, 8, 31, 0, 0, 0, DateTimeKind.Utc));

        await Verification(new NursysLicenseVerifier(NursysGateway())).RunAutomaticAsSystem(license.Id);

        var stored = await context.Credential.AsNoTracking().SingleAsync();
        Assert.True(stored.IsMultistate);
        Assert.Equal("TX", stored.CompactJurisdiction);
    }

    [Fact]
    public async Task TheCredentialList_SaysWhereTheLatestCheckCameFrom()
    {
        MakeNurse();
        Clinician.IsDemo = true;
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var license = AddCredential(Clinician.Id, state: "TX", number: "RN123456", expiry: new DateTime(2028, 8, 31, 0, 0, 0, DateTimeKind.Utc));
        var unchecked_ = AddCredential(Clinician.Id, state: "TX", number: "RN654321");
        await Verification(new NursysLicenseVerifier(NursysGateway())).RunAutomaticAsSystem(license.Id);

        var page = await Credentials.Get(new CredentialListQueryModel { ClinicianFilter = Clinician.Id });

        Assert.Equal(VerificationSourceConstants.Nursys, page.Items.Single(x => x.CredentialId == license.Id).LatestCheckSource);
        Assert.Null(page.Items.Single(x => x.CredentialId == unchecked_.Id).LatestCheckSource);
    }
}
