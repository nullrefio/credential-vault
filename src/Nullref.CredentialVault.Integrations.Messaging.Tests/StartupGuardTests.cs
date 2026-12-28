using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nullref.CredentialVault.Infrastructure;
using Nullref.CredentialVault.Integrations.Messaging.ServiceInstallers;

namespace Nullref.CredentialVault.Integrations.Messaging.Tests;

/// <summary>The start-up rule (plan section 0.1): the host refuses to start with a Simulation flag on unless Deploy:DemoMode is true.</summary>
public class StartupGuardTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values)
        => new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value))).Build();

    [Theory]
    [InlineData("Email")]
    [InlineData("Sms")]
    [InlineData("Nursys")]
    [InlineData("Screening")]
    [InlineData("DocumentReading")]
    [InlineData("Hirehub")]
    [InlineData("Vms")]
    public void AddMessagingIntegration_OneFlagOnOutsideDemoMode_ThrowsNamingIt(string flag)
    {
        var all = new[] { "Email", "Sms", "Nursys", "Screening", "DocumentReading", "Hirehub", "Vms" };
        var values = all.Select(f => ($"Simulation:{f}", f == flag ? "true" : "false")).Append(("Deploy:DemoMode", "false")).ToArray();

        var ex = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddMessagingIntegration(Config(values)));

        Assert.Contains($"Simulation:{flag}", ex.Message);
    }

    [Fact]
    public void AddMessagingIntegration_NoSettingsAtAll_Throws()
        => Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddMessagingIntegration(Config()));

    [Fact]
    public void AddMessagingIntegration_FlagsOnInDemoMode_Starts()
        => new ServiceCollection().AddMessagingIntegration(Config(("Deploy:DemoMode", "true")));
}
