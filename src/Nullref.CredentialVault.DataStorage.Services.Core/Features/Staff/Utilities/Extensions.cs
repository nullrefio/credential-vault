using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Utilities;

public static class Extensions
{
    /// <summary><paramref name="callerId"/> marks the caller's own seat, so the screen can stop an Admin demoting themselves.</summary>
    public static StaffUserModel ToModel(this DbEntity.StaffUser item, Guid callerId)
        => new()
        {
            StaffUserId = item.Id,
            Email = item.Email,
            DisplayName = item.DisplayName,
            Role = item.Role,
            IsActive = item.IsActive,
            LastLoginTimestamp = item.LastLoginTimestamp?.ToLocalDateTime(),
            IsCurrentUser = item.Id == callerId,
        };
}
