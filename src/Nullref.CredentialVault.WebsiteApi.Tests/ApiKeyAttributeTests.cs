using Nullref.CredentialVault.Infrastructure;
using Nullref.CredentialVault.WebsiteApi.Authorization;

namespace Nullref.CredentialVault.WebsiteApi.Tests;

public class ApiKeyAttributeTests
{
    private const string Good = "jobboard-key-0123456789abcdef-0123456789";

    private static PartnerApiSettings Settings(params (string Name, string Key)[] keys)
        => new() { Keys = keys.Select(x => new PartnerApiKeySetting { Name = x.Name, Key = x.Key }).ToList() };

    [Fact]
    public void Match_TheRightKey_ReturnsThePartnerName()
        => Assert.Equal("jobboard", ApiKeyAttribute.Match(Settings(("hirehub", "hirehub-key-0123456789abcdef-0123456789"), ("jobboard", Good)), Good));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong")]
    [InlineData("jobboard-key-0123456789abcdef-012345678")]
    public void Match_AMissingOrWrongKey_ReturnsNull(string? presented)
        => Assert.Null(ApiKeyAttribute.Match(Settings(("jobboard", Good)), presented));

    [Fact]
    public void Match_NoKeysConfigured_NeverMatches()
        => Assert.Null(ApiKeyAttribute.Match(new PartnerApiSettings(), Good));

    [Fact]
    public void Match_AKeyShorterThanTheMinimum_IsIgnoredEvenWhenPresentedExactly()
        => Assert.Null(ApiKeyAttribute.Match(Settings(("test", "changeme")), "changeme"));
}
