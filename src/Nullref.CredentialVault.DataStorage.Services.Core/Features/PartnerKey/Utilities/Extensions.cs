using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Utilities;

public static class Extensions
{
    public static PartnerKeyModel ToModel(this DbEntity.PartnerApiKey item)
        => new()
        {
            PartnerApiKeyId = item.Id,
            Name = item.Name,
            KeyPrefix = item.KeyPrefix,
            CreatedTimestamp = item.CreatedTimestamp.ToLocalDateTime(),
            LastUsedTimestamp = item.LastUsedTimestamp?.ToLocalDateTime(),
            RevokedTimestamp = item.RevokedTimestamp?.ToLocalDateTime(),
        };
}
