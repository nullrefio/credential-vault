using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;

public interface IPermissionService
{
    /// <summary>
    /// True when the caller is an active staff seat whose role holds at least one of the permissions. Read from the database
    /// on every call, so a role change or a deactivated seat takes effect at once. Not a CQRS method: the API's
    /// <c>HasPermission</c> filter calls it, never a controller action.
    /// </summary>
    Task<bool> HasAny(IReadOnlyCollection<PermissionConstants> permissions);
}

[ScopedLifetime]
public class PermissionService : ServiceBase, IPermissionService
{
    public PermissionService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<bool> HasAny(IReadOnlyCollection<PermissionConstants> permissions)
    {
        var seat = await _context.StaffUser
            .AsNoTracking()
            .Where(x => x.Id == _userContextService.UserId)
            .Select(x => new { x.Role, x.IsActive })
            .FirstOrDefaultAsync();

        if (seat is null || !seat.IsActive) return false;

        var held = RolePermissions.For(seat.Role);
        return permissions.Any(held.Contains);
    }
}
