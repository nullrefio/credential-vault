namespace Nullref.CredentialVault.Infrastructure.Tests;

public class SecureTokenTests
{
    [Fact]
    public void Generate_Tokens_AreLongUniqueAndUrlSafe()
    {
        var tokens = Enumerable.Range(0, 50).Select(_ => SecureToken.Generate()).ToList();

        Assert.Equal(tokens.Count, tokens.Distinct().Count());
        Assert.All(tokens, t =>
        {
            Assert.True(t.Length >= 43); // 32 bytes of base64url without padding
            Assert.DoesNotContain('+', t);
            Assert.DoesNotContain('/', t);
            Assert.DoesNotContain('=', t);
        });
    }

    [Fact]
    public void Hash_SameTokenSameHash_DifferentTokensDifferentHash_AndNeverTheToken()
    {
        var token = SecureToken.Generate();

        Assert.Equal(SecureToken.Hash(token), SecureToken.Hash(token));
        Assert.NotEqual(SecureToken.Hash(token), SecureToken.Hash(SecureToken.Generate()));
        Assert.NotEqual(token, SecureToken.Hash(token));
    }

    [Fact]
    public void Hash_FitsTheTokenHashColumns()
    {
        Assert.True(SecureToken.Hash(SecureToken.Generate()).Length <= 64);
    }

    [Fact]
    public void HashEquals_NullOrEmpty_False()
    {
        Assert.False(SecureToken.HashEquals(null, "x"));
        Assert.False(SecureToken.HashEquals("x", ""));
        Assert.True(SecureToken.HashEquals("abc", "abc"));
        Assert.False(SecureToken.HashEquals("abc", "abd"));
    }
}
