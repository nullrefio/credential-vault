namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Credential;

public class CredentialStatusServiceTests : TestBase
{
    public CredentialStatusServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    [Fact]
    public async Task Recompute_VerifiedThenTimePasses_BecomesExpiringThenExpired()
    {
        var credential = AddCredential(Clinician.Id, expiry: Now.AddDays(200));
        AddVerification(credential.Id, VerificationStatusConstants.Verified);

        Assert.Equal(CredentialStatusConstants.Verified, await Status.Recompute(credential.Id));

        Now = Now.AddDays(150); // 50 days left
        Assert.Equal(CredentialStatusConstants.Expiring, await Status.Recompute(credential.Id));

        Now = Now.AddDays(100); // 50 days past
        Assert.Equal(CredentialStatusConstants.Expired, await Status.Recompute(credential.Id));
        Assert.Equal(CredentialStatusConstants.Expired, (await context.Credential.AsNoTracking().FirstAsync(x => x.Id == credential.Id)).Status);
    }

    [Fact]
    public async Task Recompute_UsesTheLatestVerificationNotTheFirst()
    {
        var credential = AddCredential(Clinician.Id);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, checkedAt: Now.AddDays(-10));
        AddVerification(credential.Id, VerificationStatusConstants.Discrepancy, checkedAt: Now.AddDays(-1));

        Assert.Equal(CredentialStatusConstants.Flagged, await Status.Recompute(credential.Id));
    }

    [Fact]
    public async Task Recompute_UnknownCredential_NotFound()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Status.Recompute(Guid.NewGuid()));
}
