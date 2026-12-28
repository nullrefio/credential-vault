using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.Licensing.Services;
using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.Integrations.NpiData.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Verification;

public class NpiDataLicenseVerifierTests
{
    private const string Npi = "1234567893";
    private static readonly DateTime Expiry = new(2027, 3, 31);

    private static (NpiDataLicenseVerifier Verifier, NullNpiDataGateway Gateway) Build(NpiStateLicense? row)
    {
        var gateway = new NullNpiDataGateway();
        gateway.Records[Npi] = new NpiProviderRecord
        {
            Npi = Npi,
            Found = true,
            StateLicenses = row is null ? [] : [row],
        };
        return (new NpiDataLicenseVerifier(gateway), gateway);
    }

    private static NpiStateLicense Row(bool? isCurrent = true, bool? discipline = false, string number = "A12345")
        => new()
        {
            StateCode = "TX",
            Number = number,
            Found = true,
            Board = "Texas Medical Board",
            LicenseType = "Physician",
            Status = isCurrent == true ? "Active" : "Expired",
            IsCurrent = isCurrent,
            ExpirationDate = Expiry,
            HasPublicDiscipline = discipline,
        };

    private static LicenseCheckRequest Request(string number = "A12345", string state = "TX", string? npi = Npi)
        => new() { Npi = npi, StateCode = state, Number = number };

    [Fact]
    public async Task Verify_CurrentWithNoDiscipline_VerifiedWithTheBoardExpiry()
    {
        var (verifier, _) = Build(Row());

        var result = await verifier.Verify(Request());

        Assert.True(result.Handled);
        Assert.Equal(VerificationStatusConstants.Verified, result.Status);
        Assert.Equal(VerificationSourceConstants.NpiDataStateBoard, result.Source);
        Assert.Equal(Expiry, result.ObservedExpiryDate);
        Assert.False(string.IsNullOrEmpty(result.RawResponseHash));
    }

    [Fact]
    public async Task Verify_NotCurrent_Failed()
    {
        var (verifier, _) = Build(Row(isCurrent: false));

        var result = await verifier.Verify(Request());

        Assert.Equal(VerificationStatusConstants.Failed, result.Status);
    }

    [Fact]
    public async Task Verify_PublicDiscipline_DiscrepancyEvenWhenCurrent()
    {
        var (verifier, _) = Build(Row(discipline: true));

        var result = await verifier.Verify(Request());

        Assert.Equal(VerificationStatusConstants.Discrepancy, result.Status);
    }

    [Fact]
    public async Task Verify_DisciplineFlagUnreadable_VerifiedButSaysSo()
    {
        var (verifier, _) = Build(Row(discipline: null));

        var result = await verifier.Verify(Request());

        Assert.Equal(VerificationStatusConstants.Verified, result.Status);
        Assert.Contains("could not be read", result.Notes);
    }

    [Fact]
    public async Task Verify_NoDecisiveCurrentFlag_NotHandled()
    {
        var (verifier, _) = Build(Row(isCurrent: null));

        var result = await verifier.Verify(Request());

        Assert.False(result.Handled);
    }

    [Theory]
    [InlineData("A12345", true)]
    [InlineData("a 012345", true)]
    [InlineData("A99999", false)]
    public async Task CanVerify_NumberOnTheNpisOwnRecord_OnlyWhenItMatches(string number, bool expected)
    {
        var (verifier, _) = Build(Row());

        Assert.Equal(expected, await verifier.CanVerify(Request(number)));
    }

    [Fact]
    public async Task CanVerify_DifferentState_False()
    {
        var (verifier, _) = Build(Row());

        Assert.False(await verifier.CanVerify(Request(state: "CA")));
    }

    [Fact]
    public async Task CanVerify_NoNpi_False()
    {
        var (verifier, gateway) = Build(Row());

        Assert.False(await verifier.CanVerify(Request(npi: null)));
        Assert.Empty(gateway.RecordCalls);
    }

    [Fact]
    public async Task CanVerify_ManualRequest_False()
    {
        var (verifier, _) = Build(Row());
        var request = new LicenseCheckRequest { Npi = Npi, StateCode = "TX", Number = "A12345", Manual = new ManualCheckInput() };

        Assert.False(await verifier.CanVerify(request));
    }

    [Fact]
    public async Task CanVerify_NpiDataUnavailable_False()
    {
        var (verifier, gateway) = Build(Row());
        gateway.Unavailable = true;

        Assert.False(await verifier.CanVerify(Request()));
    }

    [Fact]
    public async Task CanVerifyThenVerify_SameNpi_LooksTheRecordUpOnce()
    {
        var (verifier, gateway) = Build(Row());

        await verifier.CanVerify(Request());
        await verifier.Verify(Request());

        Assert.Single(gateway.RecordCalls);
    }
}
