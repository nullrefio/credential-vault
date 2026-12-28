namespace Nullref.CredentialVault.Integrations.Messaging.Tests;

public class SenderTests
{
    private static EmailSender Email(bool simulate, MessagingSettings? settings = null)
        => new(new SimulationSettings { Email = simulate }, settings ?? new MessagingSettings(), NullLoggerFactory.Instance);

    private static SmsSender Sms(bool simulate)
        => new(new SimulationSettings { Sms = simulate }, new MessagingSettings(), NullLoggerFactory.Instance);

    [Fact]
    public async Task EmailSend_SimulationOn_AcceptsWithASimulatedId()
    {
        var result = await Email(simulate: true).Send(new EmailEnvelope("dana@example.com", "Hello", "Body"));

        Assert.True(result.Accepted);
        Assert.True(SimulatedDelivery.IsSimulated(result.ProviderMessageId));
    }

    [Fact]
    public async Task EmailSend_SimulationOff_ReturnsNotConfiguredAndDoesNotThrow()
    {
        var result = await Email(simulate: false).Send(new EmailEnvelope("dana@example.com", "Hello", "Body"));

        Assert.Equal(SendOutcome.NotConfigured, result.Outcome);
        Assert.Null(result.ProviderMessageId);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public async Task SmsSend_SimulationOn_CountsSegments()
    {
        var result = await Sms(simulate: true).Send(new SmsEnvelope("+15125550142", new string('a', 170)));

        Assert.True(result.Accepted);
        Assert.Equal(2, result.Segments);
    }

    [Fact]
    public async Task SmsSend_SimulationOff_ReturnsNotConfigured()
    {
        var result = await Sms(simulate: false).Send(new SmsEnvelope("+15125550142", "Hi"));

        Assert.Equal(SendOutcome.NotConfigured, result.Outcome);
    }

    [Theory]
    [InlineData(MessageChannelConstants.Email, "someone@bounce.example", true)]
    [InlineData(MessageChannelConstants.Email, "someone@example.com", false)]
    [InlineData(MessageChannelConstants.Sms, "+15125550000", true)]
    [InlineData(MessageChannelConstants.Sms, "+15125550142", false)]
    public void Undeliverable_RecipientPattern_FollowsTheDemoRule(MessageChannelConstants channel, string to, bool expected)
        => Assert.Equal(expected, SimulatedDelivery.Undeliverable(channel, to));

    [Fact]
    public void Delay_SameId_IsStableAndBetweenTwoAndTwentySeconds()
    {
        var id = SimulatedDelivery.NewProviderId();

        var first = SimulatedDelivery.Delay(id);

        Assert.Equal(first, SimulatedDelivery.Delay(id));
        Assert.InRange(first.TotalSeconds, 2, 20);
    }
}
