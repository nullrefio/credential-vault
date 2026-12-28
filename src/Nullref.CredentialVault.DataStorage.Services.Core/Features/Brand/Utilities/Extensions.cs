using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Utilities;

public static class Extensions
{
    public static BrandModel ToModel(this DbEntity.Brand item)
        => new()
        {
            BrandId = item.Id,
            Name = item.Name,
            IsActive = item.IsActive,
        };
}
