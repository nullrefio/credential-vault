using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Utilities;

public static class Extensions
{
    /// <summary>Statuses that mean "someone should look at this".</summary>
    public static readonly CredentialStatusConstants[] NeedsAttention =
    [
        CredentialStatusConstants.Unverified,
        CredentialStatusConstants.Expiring,
        CredentialStatusConstants.Expired,
        CredentialStatusConstants.Flagged,
    ];

    /// <summary>Credential types a person verifies. References and supporting documents have their own workflows.</summary>
    public static readonly CredentialTypeConstants[] Verifiable =
    [
        CredentialTypeConstants.StateLicense,
        CredentialTypeConstants.BoardCertification,
        CredentialTypeConstants.DeaRegistration,
        CredentialTypeConstants.LifeSupportCertificate,
    ];

    public static VerificationQueueItemModel ToQueueModel(this DbEntity.Credential item, DateTime nowUtc)
        => new()
        {
            CredentialId = item.Id,
            ClinicianId = item.ClinicianId,
            ClinicianLastName = item.Clinician?.LastName ?? string.Empty,
            ClinicianFirstName = item.Clinician?.FirstName ?? string.Empty,
            Npi = item.Clinician?.Npi,
            Type = item.Type,
            IssuingState = item.IssuingState,
            Number = item.Number,
            ExpiryDate = item.ExpiryDate?.ToLocalDate(),
            DaysUntilExpiry = item.ExpiryDate is { } expiry ? (int)(expiry.Date - nowUtc.Date).TotalDays : null,
            Status = item.Status,
            AddedTimestamp = item.CreatedTimestamp.ToLocalDateTime(),
            CanTryAutomatic = item.Type == CredentialTypeConstants.StateLicense
                && !string.IsNullOrWhiteSpace(item.Clinician?.Npi)
                && !string.IsNullOrWhiteSpace(item.IssuingState)
                && !string.IsNullOrWhiteSpace(item.Number),
        };

    public static VerificationModel ToModel(this DbEntity.Verification item)
        => new()
        {
            VerificationId = item.Id,
            CredentialId = item.CredentialId,
            Source = item.Source,
            Status = item.Status,
            CheckedTimestamp = item.CheckedTimestamp.ToLocalDateTime(),
            CheckedByUserId = item.CheckedByUserId,
            EvidenceDocumentId = item.EvidenceDocumentId,
            Notes = item.Notes,
        };
}
