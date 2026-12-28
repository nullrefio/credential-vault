namespace Nullref.CredentialVault.Integrations.Messaging.Services;

/// <summary>Sends one email. Never throws; every outcome is a <see cref="SendResult"/>.</summary>
public interface IEmailSender
{
    Task<SendResult> Send(EmailEnvelope email);
}

/// <summary>
/// The real adapter, plain SMTP (decision E1) so no provider SDK is needed: it works with SES, Postmark and SendGrid relays.
/// </summary>
[NoLifetime]
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly MessagingSettings _settings;
    private readonly ILogger _logger;

    public SmtpEmailSender(MessagingSettings settings, ILogger logger)
    {
        _settings = settings.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public Task<SendResult> Send(EmailEnvelope email)
    {
        // TODO(sim): needs SMTP host, port, user, password and a verified sending domain (SPF, DKIM) for credentialvault.cc.
        _logger.LogWarning("SMTP email sender is not built; message to {To} was not sent.", Redact.Email(email.To));
        return Task.FromResult(SendResult.NotConfigured(_settings.Smtp.IsConfigured
            ? "The SMTP sender is not built yet."
            : "Messaging:Smtp is not configured."));
    }
}

/// <summary>
/// Behaves like the real service on invented data: accepts the message, returns a <c>sim-</c> id and writes the whole message
/// to the log at Information. The delivery status that follows is faked by the message delivery sweep, see
/// <see cref="SimulatedDelivery"/>.
/// </summary>
[NoLifetime]
public sealed class SimulatedEmailSender : IEmailSender
{
    private readonly ILogger _logger;

    public SimulatedEmailSender(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public Task<SendResult> Send(EmailEnvelope email)
    {
        var id = SimulatedDelivery.NewProviderId();
        _logger.LogInformation("SIMULATED EMAIL {ProviderMessageId} to {To}\nSubject: {Subject}\n\n{Body}", id, email.To, email.Subject, email.Body);
        return Task.FromResult(SendResult.Ok(id));
    }
}

/// <summary>
/// The one registration for <see cref="IEmailSender"/> (two <c>[ScopedLifetime]</c> implementations would mean the last one wins,
/// silently). Picks the real or the simulated adapter on every call from <c>Simulation:Email</c>.
/// </summary>
[ScopedLifetime]
public sealed class EmailSender : IEmailSender
{
    private readonly SimulationSettings _simulation;
    private readonly IEmailSender _real;
    private readonly IEmailSender _simulated;

    public EmailSender(SimulationSettings simulation, MessagingSettings settings, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new SmtpEmailSender(settings, loggerFactory.CreateLogger<SmtpEmailSender>());
        _simulated = new SimulatedEmailSender(loggerFactory.CreateLogger<SimulatedEmailSender>());
    }

    public Task<SendResult> Send(EmailEnvelope email) => (_simulation.Email ? _simulated : _real).Send(email);
}
