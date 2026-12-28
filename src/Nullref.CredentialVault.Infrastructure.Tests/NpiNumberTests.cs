namespace Nullref.CredentialVault.Infrastructure.Tests;

public class NpiNumberTests
{
    [Theory]
    [InlineData("1234567893")] // the published example NPI; Luhn-valid with the 80840 prefix
    public void IsValid_ValidNpi_True(string npi) => Assert.True(NpiNumber.IsValid(npi));

    [Theory]
    [InlineData("1234567890")] // wrong check digit
    [InlineData("123456789")]  // too short
    [InlineData("12345678933")] // too long
    [InlineData("12345678a3")] // not digits
    [InlineData("")]
    [InlineData(null)]
    public void IsValid_Invalid_False(string? npi) => Assert.False(NpiNumber.IsValid(npi));
}
