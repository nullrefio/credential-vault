using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Auth;

public class AuthServiceTests : TestBase
{
    private const string Password = "test-password-1";

    public AuthServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private static readonly ITokenService Tokens = new TokenService(new JwtSettings
    {
        Issuer = "cv-tests",
        Audience = "cv-tests",
        SigningKey = "credentialvault-unit-test-signing-key-not-a-secret-0123456789",
        ExpirationDays = 1,
    });

    private AuthService Auth => new(serviceConfiguration, Tokens);
    private PasswordService Passwords => new(serviceConfiguration, notifications);

    [Fact]
    public async Task Login_StaffSeat_StaffRoleAndNoSeatRoleInTheToken()
    {
        var result = await Auth.Login(new LoginModel { Email = Admin.Email.ToUpperInvariant(), Password = Password });

        Assert.Equal(AuthRoles.Staff, result.Role);
        Assert.Equal(Admin.Id, result.UserId);
        Assert.DoesNotContain("Admin", new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken).Claims.Select(c => c.Value));
    }

    [Fact]
    public async Task Login_Clinician_ClinicianRole()
    {
        var result = await Auth.Login(new LoginModel { Email = Clinician.Email, Password = Password });

        Assert.Equal(AuthRoles.Clinician, result.Role);
    }

    [Fact]
    public async Task Login_WrongPasswordUnknownAddressAndInactiveSeat_AreTheSameFailure()
    {
        var inactive = AddStaff(StaffRoleConstants.Admin, isActive: false);

        var wrong = await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = Admin.Email, Password = "wrong-password-9" }));
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = "nobody@test.com", Password = Password }));
        var off = await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = inactive.Email, Password = Password }));

        Assert.Equal(wrong.Message, unknown.Message);
        Assert.Equal(wrong.Message, off.Message);
    }

    [Fact]
    public async Task Login_ClinicianWithNoPasswordSet_Rejected()
    {
        var clinician = await context.Clinician.SingleAsync(x => x.Id == Clinician.Id);
        clinician.PasswordHash = null;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = Clinician.Email, Password = Password }));
    }

    [Fact]
    public async Task Login_RemovedClinician_Rejected()
    {
        var clinician = await context.Clinician.SingleAsync(x => x.Id == Clinician.Id);
        clinician.DeletedAt = Now;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Login(new LoginModel { Email = Clinician.Email, Password = Password }));
    }

    [Fact]
    public async Task RequestReset_KnownAndUnknownAddress_BothSucceedAndOnlyTheKnownOneSendsAMessage()
    {
        await Passwords.RequestReset(new ForgotPasswordModel { Email = "nobody@test.com" });
        Assert.Empty(notifications.ResetTokens);

        await Passwords.RequestReset(new ForgotPasswordModel { Email = Clinician.Email });

        var sent = Assert.Single(notifications.ResetTokens);
        var stored = await context.PasswordResetToken.AsNoTracking().SingleAsync();
        Assert.Equal(SecureToken.Hash(sent.Token), stored.TokenHash);
    }

    [Fact]
    public async Task RequestReset_TwiceInAMinute_KeepsTheFirstToken()
    {
        await Passwords.RequestReset(new ForgotPasswordModel { Email = Clinician.Email });
        await Passwords.RequestReset(new ForgotPasswordModel { Email = Clinician.Email });

        Assert.Single(notifications.ResetTokens);
    }

    [Fact]
    public async Task Reset_ValidTokenAndAddress_ChangesThePasswordAndSpendsTheToken()
    {
        await Passwords.RequestReset(new ForgotPasswordModel { Email = Clinician.Email });
        var token = notifications.ResetTokens.Single().Token;

        await Passwords.Reset(new ResetPasswordModel { Email = Clinician.Email, Token = token, NewPassword = "brand-new-pass-7" });

        var login = await Auth.Login(new LoginModel { Email = Clinician.Email, Password = "brand-new-pass-7" });
        Assert.Equal(Clinician.Id, login.UserId);
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Passwords.Reset(new ResetPasswordModel { Email = Clinician.Email, Token = token, NewPassword = "another-pass-8" }));
    }

    [Fact]
    public async Task Reset_TokenIssuedToADifferentAddress_Rejected()
    {
        await Passwords.RequestReset(new ForgotPasswordModel { Email = Clinician.Email });
        var token = notifications.ResetTokens.Single().Token;

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Passwords.Reset(new ResetPasswordModel { Email = Admin.Email, Token = token, NewPassword = "brand-new-pass-7" }));
    }

    [Fact]
    public async Task Reset_AfterAnHour_Rejected()
    {
        await Passwords.RequestReset(new ForgotPasswordModel { Email = Clinician.Email });
        var token = notifications.ResetTokens.Single().Token;
        Now = Now.AddMinutes(61);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Passwords.Reset(new ResetPasswordModel { Email = Clinician.Email, Token = token, NewPassword = "brand-new-pass-7" }));
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Rejected()
    {
        SignInAs(Admin.Id);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Auth.ChangePassword(new ChangePasswordModel { CurrentPassword = "wrong-password-9", NewPassword = "brand-new-pass-7" }));
    }

    [Fact]
    public async Task ChangePassword_Correct_TakesEffect()
    {
        SignInAs(Admin.Id);

        await Auth.ChangePassword(new ChangePasswordModel { CurrentPassword = Password, NewPassword = "brand-new-pass-7" });

        Assert.NotNull(await Auth.Login(new LoginModel { Email = Admin.Email, Password = "brand-new-pass-7" }));
    }

    [Fact]
    public async Task Me_StaffSeat_ReturnsTheSeatRoleAndExactlyItsPermissions()
    {
        var viewer = AddStaff(StaffRoleConstants.Viewer);
        SignInAs(viewer.Id);

        var me = await Auth.Me();

        Assert.Equal(AuthRoles.Staff, me.Role);
        Assert.Equal(StaffRoleConstants.Viewer, me.SeatRole);
        Assert.Null(me.ClinicianId);
        Assert.Equal(viewer.DisplayName, me.DisplayName);
        Assert.Equal(RolePermissions.For(StaffRoleConstants.Viewer).OrderBy(x => (int)x), me.Permissions);
        Assert.DoesNotContain(PermissionConstants.ClinicianEdit, me.Permissions);
    }

    [Fact]
    public async Task Me_Clinician_HasNoSeatRoleAndNoPermissions()
    {
        SignInAs(Clinician.Id);

        var me = await Auth.Me();

        Assert.Equal(AuthRoles.Clinician, me.Role);
        Assert.Null(me.SeatRole);
        Assert.Equal(Clinician.Id, me.ClinicianId);
        Assert.Empty(me.Permissions);
        Assert.Equal($"{Clinician.FirstName} {Clinician.LastName}", me.DisplayName);
    }

    [Fact]
    public async Task Me_DeactivatedSeat_IsUnauthorized()
    {
        var seat = AddStaff(StaffRoleConstants.Admin, isActive: false);
        SignInAs(seat.Id);

        await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Me());
    }

    [Fact]
    public async Task Me_UnknownCaller_IsUnauthorized()
    {
        SignInAs(Guid.NewGuid());

        await Assert.ThrowsAsync<UnauthorizedException>(() => Auth.Me());
    }
}
