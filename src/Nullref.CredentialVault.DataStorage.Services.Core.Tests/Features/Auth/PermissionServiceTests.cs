using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Auth;

public class PermissionServiceTests : TestBase
{
    public PermissionServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private PermissionService Permissions => new(serviceConfiguration);

    [Theory]
    [InlineData(StaffRoleConstants.Admin, PermissionConstants.ClinicianDelete, true)]
    [InlineData(StaffRoleConstants.Credentialer, PermissionConstants.VerificationPerform, true)]
    [InlineData(StaffRoleConstants.Credentialer, PermissionConstants.ClinicianDelete, false)]
    [InlineData(StaffRoleConstants.Recruiter, PermissionConstants.PacketCreate, true)]
    [InlineData(StaffRoleConstants.Recruiter, PermissionConstants.VerificationPerform, false)]
    [InlineData(StaffRoleConstants.Recruiter, PermissionConstants.ReferenceVerify, false)]
    [InlineData(StaffRoleConstants.Viewer, PermissionConstants.ClinicianView, true)]
    [InlineData(StaffRoleConstants.Viewer, PermissionConstants.ClinicianEdit, false)]
    [InlineData(StaffRoleConstants.Viewer, PermissionConstants.AlertAcknowledge, false)]
    public async Task HasAny_ByRole_FollowsTheMap(StaffRoleConstants role, PermissionConstants permission, bool expected)
    {
        SignInAs(AddStaff(role).Id);

        Assert.Equal(expected, await Permissions.HasAny([permission]));
    }

    [Fact]
    public async Task HasAny_OrSemantics_OneMatchIsEnough()
    {
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);

        Assert.True(await Permissions.HasAny([PermissionConstants.ClinicianEdit, PermissionConstants.ClinicianView]));
    }

    [Fact]
    public async Task HasAny_DeactivatedSeat_False()
    {
        SignInAs(AddStaff(StaffRoleConstants.Admin, isActive: false).Id);

        Assert.False(await Permissions.HasAny([PermissionConstants.ClinicianView]));
    }

    [Fact]
    public async Task HasAny_ClinicianOrAnonymous_False()
    {
        SignInAs(Clinician.Id);
        Assert.False(await Permissions.HasAny([PermissionConstants.ClinicianView]));

        SignOut();
        Assert.False(await Permissions.HasAny([PermissionConstants.ClinicianView]));
    }

    [Fact]
    public async Task HasAny_RoleChangedInTheDatabase_TakesEffectAtOnce()
    {
        var seat = AddStaff(StaffRoleConstants.Admin);
        SignInAs(seat.Id);
        Assert.True(await Permissions.HasAny([PermissionConstants.ClinicianDelete]));

        var row = await context.StaffUser.SingleAsync(x => x.Id == seat.Id);
        row.Role = StaffRoleConstants.Viewer;
        await context.SaveChangesAsync();

        Assert.False(await Permissions.HasAny([PermissionConstants.ClinicianDelete]));
    }

    [Fact]
    public void RolePermissions_EveryPermissionBelongsToAdmin_AndNoRoleHoldsUnknown()
    {
        var all = Enum.GetValues<PermissionConstants>().Where(x => x != PermissionConstants.Unknown).ToList();

        Assert.All(all, p => Assert.Contains(p, RolePermissions.For(StaffRoleConstants.Admin)));
        foreach (var role in Enum.GetValues<StaffRoleConstants>())
            Assert.DoesNotContain(PermissionConstants.Unknown, RolePermissions.For(role));
    }

    [Fact]
    public void RolePermissions_EachRoleIsASubsetOfTheOneAboveIt()
    {
        Assert.All(RolePermissions.For(StaffRoleConstants.Viewer), p => Assert.Contains(p, RolePermissions.For(StaffRoleConstants.Recruiter)));
        Assert.All(RolePermissions.For(StaffRoleConstants.Recruiter), p => Assert.Contains(p, RolePermissions.For(StaffRoleConstants.Credentialer)));
        Assert.All(RolePermissions.For(StaffRoleConstants.Credentialer), p => Assert.Contains(p, RolePermissions.For(StaffRoleConstants.Admin)));
    }
}
