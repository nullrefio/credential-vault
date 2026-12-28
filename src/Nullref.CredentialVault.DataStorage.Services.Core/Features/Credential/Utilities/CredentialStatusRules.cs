namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;

/// <summary>
/// The one rule that turns a credential's latest verification plus its expiry into a status. Pure, so a
/// test can pin every branch without a database.
/// </summary>
public static class CredentialStatusRules
{
    /// <summary>Within this many days of expiry a verified credential is <c>Expiring</c> (the first alert tier).</summary>
    public const int ExpiringWindowDays = 90;

    public static CredentialStatusConstants Compute(
        VerificationStatusConstants? latestStatus,
        VerificationSourceConstants? latestSource,
        DateTime? expiryDate,
        DateTime todayUtc,
        bool resultNeedsReview = false)
    {
        var expired = expiryDate is { } expiry && expiry.Date < todayUtc.Date;

        var baseStatus = latestStatus switch
        {
            null or VerificationStatusConstants.Unknown or VerificationStatusConstants.Pending => CredentialStatusConstants.Unverified,
            VerificationStatusConstants.Verified => CredentialStatusConstants.Verified,
            VerificationStatusConstants.Failed => CredentialStatusConstants.Rejected,
            VerificationStatusConstants.Discrepancy => CredentialStatusConstants.Flagged,
            // "Not found" from a person who looked at the issuer is a finding; from an automated source it only
            // means the data set does not have the record, which says nothing about validity.
            VerificationStatusConstants.NotFoundInSource => latestSource == VerificationSourceConstants.Manual
                ? CredentialStatusConstants.Rejected
                : CredentialStatusConstants.Unverified,
            _ => CredentialStatusConstants.Unverified,
        };

        if (baseStatus is CredentialStatusConstants.Rejected or CredentialStatusConstants.Flagged)
            return baseStatus;

        // An adverse or unreviewed positive result on a health item is flagged whatever the checks say, so it cannot sit as Verified.
        if (resultNeedsReview)
            return CredentialStatusConstants.Flagged;

        if (expired)
            return CredentialStatusConstants.Expired;

        if (baseStatus == CredentialStatusConstants.Verified
            && expiryDate is { } soon
            && (soon.Date - todayUtc.Date).TotalDays <= ExpiringWindowDays)
            return CredentialStatusConstants.Expiring;

        return baseStatus;
    }
}
