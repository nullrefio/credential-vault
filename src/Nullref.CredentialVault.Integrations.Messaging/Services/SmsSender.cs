namespace Nullref.CredentialVault.Integrations.Messaging.Services;

/// <summary>Sends one text. Never throws; every outcome is a <see cref="SendResult"/>.</summary>
public interface ISmsSender
{
    Task<SendResult> Send(SmsEnvelope sms);
}

/// <summary>The real adapter: Twilio Programmable Messaging (decision E2).</summary>
[NoLifetime]
public sealed class TwilioSmsSender : ISmsSender
{
    private readonly MessagingSettings _settings;
    private readonly ILogger _logger;

    public TwilioSmsSender(MessagingSettings settings, ILogger logger)
    {
        _settings = settings.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public Task<SendResult> Send(SmsEnvelope sms)
    {
        // TODO(sim): needs Twilio account SID, auth token, a number and A2P 10DLC brand + campaign registration.
        _logger.LogWarning("Twilio SMS sender is not built; message to {To} was not sent.", PhoneNumber.Mask(sms.To));
        return Task.FromResult(SendResult.NotConfigured(_settings.Twilio.IsConfigured
            ? "The Twilio sender is not built yet."
            : "Messaging:Twilio is not configured."));
    }
}

/// <summary>Accepts the text, returns a <c>sim-</c> id and logs the message. Segments are counted as the carrier would bill them.</summary>
[NoLifetime]
public sealed class SimulatedSmsSender : ISmsSender
{
    private readonly ILogger _logger;

    public SimulatedSmsSender(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public Task<SendResult> Send(SmsEnvelope sms)
    {
        var id = SimulatedDelivery.NewProviderId();
        var segments = PhoneNumber.Segments(sms.Body);
        _logger.LogInformation("SIMULATED SMS {ProviderMessageId} to {To} ({Segments} segment(s))\n{Body}", id, PhoneNumber.Mask(sms.To), segments, sms.Body);
        return Task.FromResult(SendResult.Ok(id, segments));
    }
}

/// <summary>The one registration for <see cref="ISmsSender"/>; picks the adapter per call from <c>Simulation:Sms</c>.</summary>
[ScopedLifetime]
public sealed class SmsSender : ISmsSender
{
    private readonly SimulationSettings _simulation;
    private readonly ISmsSender _real;
    private readonly ISmsSender _simulated;

    public SmsSender(SimulationSettings simulation, MessagingSettings settings, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new TwilioSmsSender(settings, loggerFactory.CreateLogger<TwilioSmsSender>());
        _simulated = new SimulatedSmsSender(loggerFactory.CreateLogger<SimulatedSmsSender>());
    }

    public Task<SendResult> Send(SmsEnvelope sms) => (_simulation.Sms ? _simulated : _real).Send(sms);
}
