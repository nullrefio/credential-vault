namespace Nullref.CredentialVault.Infrastructure.Tests;

public class PasswordTests
{
    [Fact]
    public void Hash_ThenVerify_RoundTripsAndRejectsOtherPasswords()
    {
        var hash = PasswordHasher.Hash("correct-horse-9");

        Assert.True(PasswordHasher.Verify("correct-horse-9", hash));
        Assert.False(PasswordHasher.Verify("correct-horse-8", hash));
    }

    [Fact]
    public void Hash_SamePasswordTwice_DifferentSalts()
        => Assert.NotEqual(PasswordHasher.Hash("correct-horse-9"), PasswordHasher.Hash("correct-horse-9"));

    [Theory]
    [InlineData("short1", false)]
    [InlineData("allletterspassword", false)]
    [InlineData("1234567890123", false)]
    [InlineData("letters-and-1-number", true)]
    public void PasswordPolicy_Examples(string password, bool valid)
        => Assert.Equal(valid, PasswordPolicy.IsValid(password));
}
