using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Staff;

public class StaffServiceTests : TestBase
{
    public StaffServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private StaffService Staff => new(serviceConfiguration);
    private PasswordService Passwords => new(serviceConfiguration, notifications);

    private static readonly ITokenService Tokens = new TokenService(new JwtSettings
    {
        Issuer = "cv-tests",
        Audience = "cv-tests",
        SigningKey = "credentialvault-unit-test-signing-key-not-a-secret-0123456789",
        ExpirationDays = 1,
    });

    private AuthService Auth => new(serviceConfiguration, Tokens);

    private Task<StaffSetupLinkModel> Invite(string email = "New.Person@Test.com", StaffRoleConstants role = StaffRoleConstants.Recruiter)
        => Staff.Create(new CreateStaffUserModel { Email = email, DisplayName = "New Person", Role = role });

    [Theory]
    [InlineData(StaffRoleConstants.Credentialer)]
    [InlineData(StaffRoleConstants.Recruiter)]
    [InlineData(StaffRoleConstants.Viewer)]
    public async Task EveryOperation_NonAdmin_Forbidden(StaffRoleConstants role)
    {
        var seat = AddStaff(role);
        SignInAs(seat.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Staff.Get());
        await Assert.ThrowsAsync<ForbiddenException>(() => Invite());
        await Assert.ThrowsAsync<ForbiddenException>(() => Staff.Update(new UpdateStaffUserModel { StaffUserId = seat.Id, DisplayName = "x", Role = StaffRoleConstants.Admin, IsActive = true }));
        await Assert.ThrowsAsync<ForbiddenException>(() => Staff.CreateSetupLink(seat.Id));
    }

    [Fact]
    public async Task Get_ListsSeatsActiveFirst_AndMarksTheCaller()
    {
        AddStaff(StaffRoleConstants.Viewer, isActive: false);
        AddStaff(StaffRoleConstants.Recruiter);

        var list = (await Staff.Get()).Items.ToList();

        Assert.Equal(3, list.Count);
        Assert.False(list[^1].IsActive);
        Assert.Equal(Admin.Id, Assert.Single(list, x => x.IsCurrentUser).StaffUserId);
    }

    [Fact]
    public async Task Create_StoresALowercaseEmailAndOnlyTheTokenHash_AndTheSeatCannotSignInYet()
    {
        var created = await Invite();

        Assert.Equal("new.person@test.com", created.StaffUser.Email);
        Assert.Equal(StaffRoleConstants.Recruiter, created.StaffUser.Role);
        Assert.Equal(Now.Add(StaffService.SetupLinkLifetime).ToLocalDateTime(), created.ExpiresTimestamp);

        var token = await context.PasswordResetToken.AsNoTracking().SingleAsync();
        Assert.True(token.IsStaff);
        Assert.Equal(created.StaffUser.StaffUserId, token.UserId);
        Assert.Equal(SecureToken.Hash(created.Token), token.TokenHash);
        Assert.NotEqual(created.Token, token.TokenHash);

        await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = "new.person@test.com", Password = "anything-at-all-1" }));
    }

    [Fact]
    public async Task Create_ThenTheSetupLink_LetsThePersonChooseAPasswordAndSignIn()
    {
        var created = await Invite();
        SignOut();

        await Passwords.Reset(new ResetPasswordModel { Email = "new.person@test.com", Token = created.Token, NewPassword = "chosen-by-them-9" });

        var login = await Auth.Login(new LoginModel { Email = "new.person@test.com", Password = "chosen-by-them-9" });
        Assert.Equal(created.StaffUser.StaffUserId, login.UserId);
    }

    [Fact]
    public async Task Create_DuplicateEmail_Rejected_EvenInADifferentCase()
    {
        await Assert.ThrowsAsync<EntityExistsException>(() => Invite(Admin.Email.ToUpperInvariant()));
    }

    [Fact]
    public async Task Create_NoRole_Rejected()
        => await Assert.ThrowsAsync<RequestValidationException>(() => Invite(role: StaffRoleConstants.Unknown));

    [Fact]
    public async Task Update_ChangesRoleNameAndActiveFlag_AndADeactivatedSeatCannotSignIn()
    {
        var seat = AddStaff(StaffRoleConstants.Viewer);

        var updated = await Staff.Update(new UpdateStaffUserModel { StaffUserId = seat.Id, DisplayName = "  Renamed  ", Role = StaffRoleConstants.Credentialer, IsActive = false });

        Assert.Equal("Renamed", updated.DisplayName);
        Assert.Equal(StaffRoleConstants.Credentialer, updated.Role);
        Assert.False(updated.IsActive);
        await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = seat.Email, Password = "test-password-1" }));
    }

    [Fact]
    public async Task Update_OwnRoleOrActiveFlag_Rejected_ButOwnNameIsFine()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() => Staff.Update(new UpdateStaffUserModel { StaffUserId = Admin.Id, DisplayName = Admin.DisplayName, Role = StaffRoleConstants.Viewer, IsActive = true }));
        await Assert.ThrowsAsync<RequestValidationException>(() => Staff.Update(new UpdateStaffUserModel { StaffUserId = Admin.Id, DisplayName = Admin.DisplayName, Role = StaffRoleConstants.Admin, IsActive = false }));

        var renamed = await Staff.Update(new UpdateStaffUserModel { StaffUserId = Admin.Id, DisplayName = "Renamed Admin", Role = StaffRoleConstants.Admin, IsActive = true });
        Assert.Equal("Renamed Admin", renamed.DisplayName);
    }

    [Fact]
    public async Task Update_UnknownSeat_NotFound()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Staff.Update(new UpdateStaffUserModel { StaffUserId = Guid.NewGuid(), DisplayName = "x", Role = StaffRoleConstants.Viewer, IsActive = true }));

    [Fact]
    public async Task Update_Deactivating_SpendsOutstandingLinks()
    {
        var created = await Invite();

        await Staff.Update(new UpdateStaffUserModel { StaffUserId = created.StaffUser.StaffUserId, DisplayName = "New Person", Role = StaffRoleConstants.Recruiter, IsActive = false });

        Assert.NotNull((await context.PasswordResetToken.AsNoTracking().SingleAsync()).UsedTimestamp);
    }

    [Fact]
    public async Task CreateSetupLink_ReplacesTheOutstandingLink()
    {
        var first = await Invite();
        Now = Now.AddHours(1);

        var second = await Staff.CreateSetupLink(first.StaffUser.StaffUserId);
        SignOut();

        await Assert.ThrowsAsync<UnauthorizedException>(() => Passwords.Reset(new ResetPasswordModel { Email = "new.person@test.com", Token = first.Token, NewPassword = "chosen-by-them-9" }));
        await Passwords.Reset(new ResetPasswordModel { Email = "new.person@test.com", Token = second.Token, NewPassword = "chosen-by-them-9" });
    }

    [Fact]
    public async Task CreateSetupLink_DeactivatedSeat_Rejected()
    {
        var seat = AddStaff(StaffRoleConstants.Viewer, isActive: false);

        await Assert.ThrowsAsync<RequestValidationException>(() => Staff.CreateSetupLink(seat.Id));
    }
}
