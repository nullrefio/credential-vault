using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Utilities;

public static class Extensions
{
    /// <summary>A request nobody answered in time reads as Expired without a write.</summary>
    public static ReferenceStatusConstants EffectiveStatus(this DbEntity.ReferenceRequest item, DateTime now)
        => item.Status == ReferenceStatusConstants.Requested && item.ExpiresTimestamp <= now
            ? ReferenceStatusConstants.Expired
            : item.Status;

    public static ReferenceRequestModel ToModel(this DbEntity.ReferenceRequest item, DateTime now)
        => new()
        {
            ReferenceRequestId = item.Id,
            ClinicianId = item.ClinicianId,
            CredentialId = item.CredentialId,
            RefereeName = item.RefereeName,
            RefereeEmail = item.RefereeEmail,
            Status = item.EffectiveStatus(now),
            RequestedTimestamp = item.RequestedTimestamp.ToLocalDateTime(),
            ExpiresTimestamp = item.ExpiresTimestamp.ToLocalDateTime(),
            RespondedTimestamp = item.RespondedTimestamp?.ToLocalDateTime(),
            VerifiedByUserId = item.VerifiedByUserId,
            Response = item.Responses is null ? null : new ReferenceResponseModel
            {
                Relationship = item.Responses.Relationship,
                HowLong = item.Responses.HowLong,
                Rating = item.Responses.Rating,
                WouldRecommend = item.Responses.WouldRecommend,
                Comments = item.Responses.Comments,
            },
        };
}
