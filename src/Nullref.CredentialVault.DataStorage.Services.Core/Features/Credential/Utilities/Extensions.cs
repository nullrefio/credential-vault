using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;

public static class Extensions
{
    /// <summary>Reads <c>Clinician</c>, so the query needs <see cref="WithCredentialIncludes"/>; lazy loading is off.</summary>
    public static CredentialModel ToModel(this DbEntity.Credential item, DateTime nowUtc)
        => new()
        {
            CredentialId = item.Id,
            ClinicianId = item.ClinicianId,
            ClinicianLastName = item.Clinician?.LastName ?? string.Empty,
            ClinicianFirstName = item.Clinician?.FirstName ?? string.Empty,
            Type = item.Type,
            IssuingBody = item.IssuingBody,
            IssuingState = item.IssuingState,
            Number = item.Number,
            SubType = item.SubType,
            Result = item.Result == HealthResultConstants.Unknown ? null : item.Result,
            ResultDate = item.ResultDate?.ToLocalDate(),
            IsMultistate = item.IsMultistate,
            CompactJurisdiction = item.CompactJurisdiction,
            IssueDate = item.IssueDate?.ToLocalDate(),
            ExpiryDate = item.ExpiryDate?.ToLocalDate(),
            Status = item.Status,
            StatusTimestamp = item.StatusTimestamp.ToLocalDateTime(),
            DaysUntilExpiry = item.ExpiryDate is { } expiry ? (int)(expiry.Date - nowUtc.Date).TotalDays : null,
        };

    public static IQueryable<DbEntity.Credential> WithCredentialIncludes(this IQueryable<DbEntity.Credential> source)
        => source.Include(x => x.Clinician);

    public static IQueryable<DbEntity.Credential> NotDeleted(this IQueryable<DbEntity.Credential> source)
        => source.Where(x => x.DeletedAt == null && x.Clinician.DeletedAt == null);
}
