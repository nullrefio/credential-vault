using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;

internal static class Extensions
{
    public static ReportExportModel ToModel(this DbEntity.ReportExport item)
        => new()
        {
            ExportId = item.Id,
            ReportKey = item.ReportKey,
            Format = item.Format,
            FileName = item.FileName,
            Parameters = item.Parameters,
            RowCount = item.RowCount,
            ByteCount = item.ByteCount,
            FileSha256 = item.FileSha256,
            StaffUserId = item.StaffUserId,
            StaffName = item.StaffUser.DisplayName,
            ExportedTimestamp = item.CreatedTimestamp.ToLocalDateTime(),
        };
}
