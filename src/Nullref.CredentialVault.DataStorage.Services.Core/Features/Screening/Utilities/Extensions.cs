using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Utilities;

public static class Extensions
{
    /// <summary><paramref name="canSeeResults"/> is false for seats that may not see health results: they get the order's status but no outcome, note or credential.</summary>
    public static ScreeningOrderModel ToModel(this DbEntity.ScreeningOrder x, bool canSeeResults) => new()
    {
        ScreeningOrderId = x.Id,
        ClinicianId = x.ClinicianId,
        Kind = x.Kind,
        Vendor = x.Vendor,
        Package = x.Package,
        Status = x.Status,
        Outcome = canSeeResults && x.Status == ScreeningStatusConstants.Complete ? x.Outcome : null,
        Note = canSeeResults ? x.Note : null,
        OrderedTimestamp = x.OrderedTimestamp.ToLocalDateTime(),
        CompletedTimestamp = x.CompletedTimestamp?.ToLocalDateTime(),
        CredentialId = canSeeResults ? x.CredentialId : null,
    };
}
