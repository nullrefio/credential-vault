using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Credential;

public class CredentialStatusRulesTests
{
    private static readonly DateTime Today = new(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Compute_NoVerification_Unverified()
        => Assert.Equal(CredentialStatusConstants.Unverified, CredentialStatusRules.Compute(null, null, null, Today));

    [Fact]
    public void Compute_PendingVerification_Unverified()
        => Assert.Equal(CredentialStatusConstants.Unverified,
            CredentialStatusRules.Compute(VerificationStatusConstants.Pending, VerificationSourceConstants.Manual, null, Today));

    [Fact]
    public void Compute_VerifiedFarFromExpiry_Verified()
        => Assert.Equal(CredentialStatusConstants.Verified,
            CredentialStatusRules.Compute(VerificationStatusConstants.Verified, VerificationSourceConstants.Manual, Today.AddDays(400), Today));

    [Fact]
    public void Compute_VerifiedWithNoExpiry_Verified()
        => Assert.Equal(CredentialStatusConstants.Verified,
            CredentialStatusRules.Compute(VerificationStatusConstants.Verified, VerificationSourceConstants.Manual, null, Today));

    [Theory]
    [InlineData(90, CredentialStatusConstants.Expiring)]
    [InlineData(91, CredentialStatusConstants.Verified)]
    [InlineData(1, CredentialStatusConstants.Expiring)]
    [InlineData(0, CredentialStatusConstants.Expiring)]
    [InlineData(-1, CredentialStatusConstants.Expired)]
    public void Compute_VerifiedNearExpiry_UsesNinetyDayWindow(int daysUntilExpiry, CredentialStatusConstants expected)
        => Assert.Equal(expected,
            CredentialStatusRules.Compute(VerificationStatusConstants.Verified, VerificationSourceConstants.Manual, Today.AddDays(daysUntilExpiry), Today));

    [Fact]
    public void Compute_UnverifiedAndPastExpiry_Expired()
        => Assert.Equal(CredentialStatusConstants.Expired, CredentialStatusRules.Compute(null, null, Today.AddDays(-30), Today));

    [Fact]
    public void Compute_Discrepancy_FlaggedEvenWhenExpired()
        => Assert.Equal(CredentialStatusConstants.Flagged,
            CredentialStatusRules.Compute(VerificationStatusConstants.Discrepancy, VerificationSourceConstants.Manual, Today.AddDays(-30), Today));

    [Fact]
    public void Compute_Failed_Rejected()
        => Assert.Equal(CredentialStatusConstants.Rejected,
            CredentialStatusRules.Compute(VerificationStatusConstants.Failed, VerificationSourceConstants.Manual, null, Today));

    [Fact]
    public void Compute_NotFoundByAPerson_Rejected()
        => Assert.Equal(CredentialStatusConstants.Rejected,
            CredentialStatusRules.Compute(VerificationStatusConstants.NotFoundInSource, VerificationSourceConstants.Manual, null, Today));

    [Fact]
    public void Compute_NotFoundByAnAutomatedSource_StaysUnverified()
        => Assert.Equal(CredentialStatusConstants.Unverified,
            CredentialStatusRules.Compute(VerificationStatusConstants.NotFoundInSource, VerificationSourceConstants.NpiDataStateBoard, null, Today));
}
