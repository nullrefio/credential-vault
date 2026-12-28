using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;

public static class Extensions
{
    public static CompactJurisdictionModel ToModel(this DbEntity.CompactJurisdiction item)
        => new()
        {
            StateCode = item.StateCode,
            Compact = item.Compact,
            IsMember = item.IsMember,
            ImplementationStatus = item.ImplementationStatus,
            EffectiveDate = item.EffectiveDate?.ToLocalDate(),
            VerifiedOn = item.VerifiedOn.ToLocalDate(),
        };
}
