using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;

public static class Extensions
{
    public static HealthItemTypeModel ToModel(this DbEntity.HealthItemType item)
        => new()
        {
            HealthItemTypeId = item.Id,
            CredentialType = item.CredentialType,
            SubType = item.SubType,
            ValidityKind = item.ValidityKind,
            ValidityAmount = item.ValidityAmount,
            SeasonEndMonth = item.SeasonEndMonth,
            SeasonEndDay = item.SeasonEndDay,
            AllowsDeclination = item.AllowsDeclination,
            IsActive = item.IsActive,
        };
}
