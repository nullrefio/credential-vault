namespace Nullref.CredentialVault.Integrations.Messaging.Models;

/// <summary>What a sender did with a message. <see cref="NotConfigured"/> is not a failure of the message: the real adapter is not built or its settings are empty.</summary>
public enum SendOutcome
{
    Accepted = 1,
    NotConfigured = 2,
    Rejected = 3,
}

/// <summary>
/// The answer from <see cref="Services.IEmailSender"/> and <see cref="Services.ISmsSender"/>. Senders never throw (standards
/// section 8 seams): every outcome, including a provider error, is a value.
/// </summary>
public sealed record SendResult(SendOutcome Outcome, string? ProviderMessageId = null, string? Error = null, int Segments = 0)
{
    public bool Accepted => Outcome == SendOutcome.Accepted;

    public static SendResult Ok(string providerMessageId, int segments = 0) => new(SendOutcome.Accepted, providerMessageId, null, segments);

    public static SendResult NotConfigured(string reason) => new(SendOutcome.NotConfigured, null, reason);

    public static SendResult Rejected(string error) => new(SendOutcome.Rejected, null, error);
}

/// <summary>One email. The body is plain text; the sender adds nothing to it.</summary>
public sealed record EmailEnvelope(string To, string Subject, string Body, string? ReplyTo = null);

/// <summary><paramref name="To"/> is E.164. The body already carries the sender identification and the STOP/HELP line where the rules require it.</summary>
public sealed record SmsEnvelope(string To, string Body);
