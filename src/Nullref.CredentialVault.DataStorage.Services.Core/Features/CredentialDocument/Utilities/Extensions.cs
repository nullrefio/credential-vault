using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Utilities;

public static class Extensions
{
    public static CredentialDocumentModel ToModel(this DbEntity.CredentialDocument item)
        => new()
        {
            CredentialDocumentId = item.Id,
            ClinicianId = item.ClinicianId,
            CredentialId = item.CredentialId,
            FileName = item.FileName,
            ContentType = item.ContentType,
            SizeBytes = item.SizeBytes,
            UploadedTimestamp = item.CreatedTimestamp.ToLocalDateTime(),
        };
}
