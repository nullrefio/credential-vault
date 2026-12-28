using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;

public interface IAuthService
{
    [CommandMethod]
    Task<TokenResultModel> Login(LoginModel model);

    [CommandMethod]
    Task ChangePassword(ChangePasswordModel model);

    [QueryMethod]
    Task<CurrentUserModel> Me();
}

/// <summary>Staff and clinician sign-in and password change. Reset is in <see cref="PasswordService"/>.</summary>
/// <remarks>
/// One failure for "no such account", "inactive" and "wrong password" alike, and a dummy hash check when
/// there is no account, so neither the message nor the timing says which addresses exist.
/// </remarks>
[ScopedLifetime]
public class AuthService : ServiceBase, IAuthService
{
    private static readonly string s_dummyHash = PasswordHasher.Hash(Guid.NewGuid().ToString("N"));

    private readonly ITokenService _tokenService;

    public AuthService(IServiceConfiguration serviceConfiguration, ITokenService tokenService)
        : base(serviceConfiguration)
    {
        _tokenService = tokenService.ThrowIfArgumentNull();
    }

    public async Task<TokenResultModel> Login(LoginModel model)
    {
        model.Validate();
        var email = model.Email.Trim().ToLowerInvariant();

        var staff = await _context.StaffUser.FirstOrDefaultAsync(x => x.Email == email);
        if (staff is not null)
        {
            if (!staff.IsActive || !PasswordHasher.Verify(model.Password, staff.PasswordHash))
                throw new UnauthorizedException();

            staff.LastLoginTimestamp = _dateService.CurrentDate;
            await _context.SaveChangesAsync();
            return ToResult(_tokenService.Create(staff.Id, staff.Email, AuthRoles.Staff), staff.Id, AuthRoles.Staff);
        }

        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Email == email);
        var hash = clinician?.PasswordHash;
        var passwordOk = PasswordHasher.Verify(model.Password, hash ?? s_dummyHash);
        if (clinician is null || hash is null || !clinician.IsActive || clinician.DeletedAt is not null || !passwordOk)
            throw new UnauthorizedException();

        return ToResult(_tokenService.Create(clinician.Id, clinician.Email, AuthRoles.Clinician), clinician.Id, AuthRoles.Clinician);
    }

    public async Task ChangePassword(ChangePasswordModel model)
    {
        model.Validate();
        var callerId = _userContextService.UserId;

        var staff = await _context.StaffUser.FirstOrDefaultAsync(x => x.Id == callerId);
        if (staff is not null)
        {
            if (!PasswordHasher.Verify(model.CurrentPassword, staff.PasswordHash))
                throw new UnauthorizedException();
            staff.PasswordHash = PasswordHasher.Hash(model.NewPassword);
            await _context.SaveChangesAsync();
            return;
        }

        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == callerId);
        if (clinician is null || clinician.PasswordHash is null
            || !PasswordHasher.Verify(model.CurrentPassword, clinician.PasswordHash))
            throw new UnauthorizedException();

        clinician.PasswordHash = PasswordHasher.Hash(model.NewPassword);
        await _context.SaveChangesAsync();
    }

    public async Task<CurrentUserModel> Me()
    {
        var callerId = _userContextService.UserId;

        var staff = await _context.StaffUser
            .AsNoTracking()
            .Where(x => x.Id == callerId && x.IsActive)
            .Select(x => new { x.DisplayName, x.Role })
            .FirstOrDefaultAsync();
        if (staff is not null)
            return new CurrentUserModel
            {
                UserId = callerId,
                Role = AuthRoles.Staff,
                DisplayName = staff.DisplayName,
                SeatRole = staff.Role,
                Permissions = RolePermissions.For(staff.Role).OrderBy(x => (int)x).ToList(),
            };

        var clinician = await _context.Clinician
            .AsNoTracking()
            .Where(x => x.Id == callerId && x.IsActive && x.DeletedAt == null)
            .Select(x => new { x.FirstName, x.LastName })
            .FirstOrDefaultAsync();
        if (clinician is null)
            throw new UnauthorizedException();

        return new CurrentUserModel
        {
            UserId = callerId,
            Role = AuthRoles.Clinician,
            ClinicianId = callerId,
            DisplayName = $"{clinician.FirstName} {clinician.LastName}",
        };
    }

    private static TokenResultModel ToResult((string AccessToken, DateTime ExpiresAtUtc) token, Guid userId, string role)
        => new()
        {
            AccessToken = token.AccessToken,
            ExpiresAtUtc = NodaTime.LocalDateTime.FromDateTime(token.ExpiresAtUtc),
            Role = role,
            UserId = userId,
        };
}
