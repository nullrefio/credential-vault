using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Utilities;

public static class Extensions
{
    /// <summary>Only a currently-good credential may be put in front of a facility.</summary>
    public static readonly CredentialStatusConstants[] Shareable = [CredentialStatusConstants.Verified, CredentialStatusConstants.Expiring];

    public static bool IsClosed(this DbEntity.Packet item, DateTime now) => item.RevokedTimestamp is not null || item.ExpiresTimestamp <= now;

    /// <summary>Needs <c>PacketItemList</c> loaded; counts and last view are passed in (they come from the access table).</summary>
    public static PacketModel ToModel(this DbEntity.Packet item, DateTime now, int viewCount, DateTime? lastViewed)
        => new()
        {
            PacketId = item.Id,
            ClinicianId = item.ClinicianId,
            Title = item.Title,
            RecipientNote = item.RecipientNote,
            CreatedTimestamp = item.CreatedTimestamp.ToLocalDateTime(),
            ExpiresTimestamp = item.ExpiresTimestamp.ToLocalDateTime(),
            RevokedTimestamp = item.RevokedTimestamp?.ToLocalDateTime(),
            IsClosed = item.IsClosed(now),
            ItemCount = item.PacketItemList.Count,
            ViewCount = viewCount,
            LastViewedTimestamp = lastViewed?.ToLocalDateTime(),
            CredentialIds = item.PacketItemList.OrderBy(x => x.SortOrder).Select(x => x.CredentialId).ToList(),
            IncludeEvidence = item.IncludeEvidence,
        };

    /// <summary><paramref name="fileName"/> is looked up once for the whole page by the caller, so this never queries.</summary>
    public static PacketAccessModel ToModel(this DbEntity.PacketAccess item, string? fileName)
        => new()
        {
            PacketAccessId = item.Id,
            AccessedTimestamp = item.AccessedTimestamp.ToLocalDateTime(),
            IpAddress = item.IpAddress,
            UserAgent = item.UserAgent,
            CredentialDocumentId = item.CredentialDocumentId,
            FileName = fileName,
        };
}
