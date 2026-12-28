using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Utilities;

public static class Extensions
{
    public static SignatureModel ToModel(this DbEntity.Signature x) => new()
    {
        SignatureId = x.Id,
        ClinicianId = x.ClinicianId,
        EntityType = x.EntityType,
        EntityId = x.EntityId,
        Version = x.Version,
        TypedName = x.TypedName,
        HasDrawnSignature = x.ImageStorageKey is not null,
        ConsentText = x.ConsentText,
        ContentSha256 = x.ContentSha256,
        SignedTimestamp = x.SignedTimestamp.ToLocalDateTime(),
        SignedByStaff = x.SignerIsStaff,
        IpAddress = x.IpAddress,
    };
}
