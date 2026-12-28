namespace Nullref.CredentialVault.Infrastructure.Tests;

public class SimulationAndPhoneTests
{
    [Fact]
    public void EnsureAllowed_FlagOnWithDemoModeOff_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            SimulationGuard.EnsureAllowed(new SimulationSettings { Email = true }, new DeploySettings { DemoMode = false }));

        Assert.Contains("Simulation:Email", ex.Message);
    }

    [Fact]
    public void EnsureAllowed_FlagsOnInDemoMode_Passes()
        => SimulationGuard.EnsureAllowed(new SimulationSettings(), new DeploySettings { DemoMode = true });

    [Fact]
    public void EnsureAllowed_EveryFlagOffWithDemoModeOff_Passes()
        => SimulationGuard.EnsureAllowed(
            new SimulationSettings { Email = false, Sms = false, Nursys = false, Screening = false, DocumentReading = false, Hirehub = false, Vms = false },
            new DeploySettings { DemoMode = false });

    [Theory]
    [InlineData("(512) 555-0142", "+15125550142")]
    [InlineData("512.555.0142", "+15125550142")]
    [InlineData("1-512-555-0142", "+15125550142")]
    [InlineData("+44 20 7946 0958", "+442079460958")]
    [InlineData("555-0142", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ToE164_Input_Normalised(string? raw, string? expected)
        => Assert.Equal(expected, PhoneNumber.ToE164(raw));

    [Fact]
    public void Mask_ShowsOnlyTheLastFourDigits()
        => Assert.Equal("(•••) •••-0142", PhoneNumber.Mask("+15125550142"));

    [Theory]
    [InlineData("", 0)]
    [InlineData("hello", 1)]
    [InlineData(160, 1)]
    [InlineData(161, 2)]
    [InlineData(306, 2)]
    [InlineData(307, 3)]
    public void Segments_Length_FollowsGsmRules(object input, int expected)
    {
        var body = input is int n ? new string('a', n) : (string)input;
        Assert.Equal(expected, PhoneNumber.Segments(body));
    }

    [Fact]
    public void Segments_NonGsmCharacter_UsesTheShorterUcs2Limit()
        => Assert.Equal(2, PhoneNumber.Segments(new string('a', 70) + "é"));
}
