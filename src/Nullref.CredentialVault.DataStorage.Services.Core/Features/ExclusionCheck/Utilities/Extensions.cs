using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Utilities;

public static class Extensions
{
    public static ExclusionCheckModel ToModel(this DbEntity.ExclusionCheck item)
        => new()
        {
            ExclusionCheckId = item.Id,
            ClinicianId = item.ClinicianId,
            ListName = item.ListName,
            Source = item.Source,
            Outcome = item.Outcome,
            CheckedTimestamp = item.CheckedTimestamp.ToLocalDateTime(),
            CheckedByUserId = item.CheckedByUserId,
            EvidenceDocumentId = item.EvidenceDocumentId,
            Detail = item.Detail,
        };
}
