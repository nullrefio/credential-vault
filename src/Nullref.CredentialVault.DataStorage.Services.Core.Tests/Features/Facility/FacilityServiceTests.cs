using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Facility;

public class FacilityServiceTests : TestBase
{
    public FacilityServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private FacilityService Facilities => new(serviceConfiguration);

    private static CreateFacilityModel NewFacility(string name = "Memorial Hospital", string state = "tx")
        => new() { Name = name, City = "Austin", State = state, VmsKind = VmsKindConstants.None };

    [Fact]
    public async Task Create_StoresTheStateInUpperCase()
    {
        var created = await Facilities.Create(NewFacility());

        Assert.Equal("TX", created.State);
        Assert.True(created.IsActive);
    }

    [Fact]
    public async Task Create_TheSameNameInTheSameState_IsRefused()
    {
        await Facilities.Create(NewFacility());

        await Assert.ThrowsAsync<EntityExistsException>(() => Facilities.Create(NewFacility(state: "TX")));
        await Facilities.Create(NewFacility(state: "OK"));
    }

    [Theory]
    [InlineData("", "TX")]
    [InlineData("Memorial", "Texas")]
    [InlineData("Memorial", "1X")]
    public async Task Create_BadInput_IsRefused(string name, string state)
    {
        await Assert.ThrowsAsync<RequestValidationException>(() => Facilities.Create(NewFacility(name, state)));
    }

    [Fact]
    public async Task Update_CanMakeAFacilityInactive_AndTheListFiltersOnIt()
    {
        var created = await Facilities.Create(NewFacility());
        await Facilities.Create(NewFacility("Other Hospital"));

        await Facilities.Update(new UpdateFacilityModel { FacilityId = created.FacilityId, Name = created.Name, State = "TX", VmsKind = VmsKindConstants.Generic, VmsFacilityCode = "MEM-1", IsActive = false });

        var active = await Facilities.Get(new FacilityQueryModel { IsActiveFilter = true });
        var found = await Facilities.Get(created.FacilityId);
        Assert.Single(active.Items);
        Assert.False(found.IsActive);
        Assert.Equal(VmsKindConstants.Generic, found.VmsKind);
        Assert.Equal("MEM-1", found.VmsFacilityCode);
    }

    [Fact]
    public async Task Write_NeedsAdminOrCredentialer_ButEveryStaffSeatCanRead()
    {
        await Facilities.Create(NewFacility());

        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Facilities.Create(NewFacility("Another")));
        Assert.Single((await Facilities.Get(new FacilityQueryModel())).Items);

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        await Facilities.Create(NewFacility("Another"));

        SignInAs(Clinician.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Facilities.Get(new FacilityQueryModel()));
    }
}
