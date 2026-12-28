using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Services;
using Nullref.CredentialVault.Integrations.Hirehub.Models;
using Nullref.CredentialVault.Integrations.Hirehub.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Standing;

public class StandingServiceTests : TestBase
{
    private const string Npi = "1234567893"; // the published example NPI; Luhn-valid

    public StandingServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private StandingService Standing => new(serviceConfiguration, new CredentialSummaryService(NullLoggerFactory.Instance, context));

    [Fact]
    public async Task GetByNpi_AllCredentialsVerified_Verified_AndNeedsNoSignIn()
    {
        var clinician = AddClinician(Npi);
        AddCredential(clinician.Id, status: CredentialStatusConstants.Verified, expiry: Now.AddDays(400));
        SignOut();

        var standing = await Standing.GetByNpi(Npi);

        Assert.Equal(CredentialStanding.Verified, standing.Standing);
        Assert.Equal(Npi, standing.Npi);
        Assert.Equal(1, standing.Total);
        Assert.Equal(1, standing.Verified);
    }

    [Fact]
    public async Task GetByNpi_AnExpiredCredential_Blocked()
    {
        var clinician = AddClinician(Npi);
        AddCredential(clinician.Id, status: CredentialStatusConstants.Verified, expiry: Now.AddDays(400));
        AddCredential(clinician.Id, status: CredentialStatusConstants.Expired, expiry: Now.AddDays(-5));

        var standing = await Standing.GetByNpi(Npi);

        Assert.Equal(CredentialStanding.Blocked, standing.Standing);
        Assert.Equal(1, standing.Blocked);
    }

    [Fact]
    public async Task GetByNpi_NothingOnFile_Incomplete()
    {
        AddClinician(Npi);

        Assert.Equal(CredentialStanding.Incomplete, (await Standing.GetByNpi(Npi)).Standing);
    }

    [Fact]
    public async Task GetByNpi_SameNpiOnTwoRecords_TheWorstStandingWins()
    {
        var good = AddClinician(Npi);
        AddCredential(good.Id, status: CredentialStatusConstants.Verified, expiry: Now.AddDays(400));
        var bad = AddClinician(Npi);
        AddCredential(bad.Id, status: CredentialStatusConstants.Rejected);

        Assert.Equal(CredentialStanding.Blocked, (await Standing.GetByNpi(Npi)).Standing);
    }

    [Fact]
    public async Task GetByNpi_UnknownNpi_NotFound()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Standing.GetByNpi(Npi));

    [Fact]
    public async Task GetByNpi_DeactivatedClinician_NotFound()
    {
        var clinician = AddClinician(Npi);
        var tracked = await context.Clinician.SingleAsync(x => x.Id == clinician.Id);
        tracked.IsActive = false;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Standing.GetByNpi(Npi));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("1234567890")] // right length, fails the check digit
    [InlineData("12345abcde")]
    public async Task GetByNpi_NotAValidNpi_Rejected(string npi)
        => await Assert.ThrowsAsync<RequestValidationException>(() => Standing.GetByNpi(npi));
}
