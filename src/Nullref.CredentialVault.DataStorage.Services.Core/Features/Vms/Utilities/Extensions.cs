using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Utilities;

public static class Extensions
{
    public static VmsSubmissionModel ToModel(this DbEntity.VmsSubmission x) => new()
    {
        VmsSubmissionId = x.Id, AssignmentId = x.AssignmentId, Status = x.Status, FacilityCode = x.FacilityCode, Reference = x.Reference, Note = x.Note,
        SubmittedTimestamp = x.SubmittedTimestamp.ToLocalDateTime(), LastCheckedTimestamp = x.LastCheckedTimestamp?.ToLocalDateTime(),
        History = (x.History ?? []).Select(h => new VmsHistoryModel { Status = h.Status, At = h.At.ToLocalDateTime(), Note = h.Note }).ToList(),
    };
}
