namespace Nullref.CredentialVault.Integrations.Hirehub.Tests;

/// <remarks>Unverified: not compiled or run (no .NET SDK was available when written).</remarks>
public class CredentialRollupTests
{
    private static readonly DateTime Now = new(2026, 10, 24, 12, 0, 0, DateTimeKind.Utc);

    private static CredentialSummary Roll(bool listed = false, params CredentialStatusConstants[] statuses)
        => CredentialRollup.Summarise(Guid.NewGuid(), statuses, listed, Now);

    [Fact]
    public void NoCredentials_IsIncomplete() => Assert.Equal(CredentialStanding.Incomplete, Roll().Standing);

    [Fact]
    public void AllVerified_IsVerified()
        => Assert.Equal(CredentialStanding.Verified, Roll(false, CredentialStatusConstants.Verified, CredentialStatusConstants.Verified).Standing);

    [Fact]
    public void VerifiedAndExpiring_IsExpiring()
        => Assert.Equal(CredentialStanding.Expiring, Roll(false, CredentialStatusConstants.Verified, CredentialStatusConstants.Expiring).Standing);

    [Fact]
    public void AnyUnverified_IsIncomplete()
        => Assert.Equal(CredentialStanding.Incomplete, Roll(false, CredentialStatusConstants.Verified, CredentialStatusConstants.Unverified).Standing);

    [Theory]
    [InlineData(CredentialStatusConstants.Expired)]
    [InlineData(CredentialStatusConstants.Flagged)]
    [InlineData(CredentialStatusConstants.Rejected)]
    public void AnyBadStatus_IsBlocked_EvenWhenTheRestAreVerified(CredentialStatusConstants bad)
        => Assert.Equal(CredentialStanding.Blocked, Roll(false, CredentialStatusConstants.Verified, bad).Standing);

    [Fact]
    public void ExclusionListed_Blocks_EvenWhenEverythingIsVerified()
    {
        var summary = Roll(true, CredentialStatusConstants.Verified);
        Assert.Equal(CredentialStanding.Blocked, summary.Standing);
        Assert.True(summary.ExclusionListed);
    }

    [Fact]
    public void Counts_AddUp()
    {
        var s = Roll(false, CredentialStatusConstants.Verified, CredentialStatusConstants.Expiring, CredentialStatusConstants.Expired, CredentialStatusConstants.Unverified);
        Assert.Equal(4, s.Total);
        Assert.Equal((1, 1, 1, 1), (s.Verified, s.Expiring, s.Blocked, s.Unverified));
    }
}
