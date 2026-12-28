using Nullref.CredentialVault.Integrations.Licensing.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Verification;

public class LicenseNumberTests
{
    [Theory]
    [InlineData("a 012345", "A12345")]
    [InlineData("A12345", "A12345")]
    [InlineData("0050505", "50505")]
    [InlineData("0", "0")]
    [InlineData("000", "0")]
    [InlineData("TX-0001", "TX1")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    public void Normalize_Value_ExpectedForm(string? value, string expected)
        => Assert.Equal(expected, LicenseNumber.Normalize(value));

    [Fact]
    public void Normalize_DifferentLettersOrDigits_StayDifferent()
    {
        Assert.NotEqual(LicenseNumber.Normalize("A12345"), LicenseNumber.Normalize("B12345"));
        Assert.NotEqual(LicenseNumber.Normalize("A12345"), LicenseNumber.Normalize("A12346"));
    }
}
