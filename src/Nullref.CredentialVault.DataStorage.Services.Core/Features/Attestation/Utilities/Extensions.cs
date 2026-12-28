using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Utilities;

public static class Extensions
{
    public static AttestationTemplateModel ToModel(this DbEntity.AttestationTemplate item)
        => new()
        {
            AttestationTemplateId = item.Id,
            Name = item.Name,
            Body = item.Body,
            Version = item.Version,
            RequiresSignature = item.RequiresSignature,
            ValidityMonths = item.ValidityMonths,
            IsActive = item.IsActive,
        };
}
