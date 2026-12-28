using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;
using Nullref.CredentialVault.Integrations.Messaging.Models;
using Nullref.CredentialVault.Integrations.Messaging.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;

/// <summary>One request to message someone. A channel with no usable address or no consent simply does not get one.</summary>
public sealed class OutboundRequest
{
    public required MessageKindConstants Kind { get; init; }

    public required string TemplateKey { get; init; }

    public required IReadOnlyList<MessageChannelConstants> Channels { get; init; }

    /// <summary>A clinician recipient: address and phone come from the record, consent from their contact preference.</summary>
    public Guid? ClinicianId { get; init; }

    /// <summary>A staff recipient (email only).</summary>
    public Guid? StaffUserId { get; init; }

    /// <summary>An email address for a recipient who is neither (a referee, a facility contact, a password reset).</summary>
    public string? ToEmail { get; init; }

    /// <summary>Values for the template's <c>{{placeholders}}</c>. A secret link goes in as <c>link</c>.</summary>
    public IReadOnlyDictionary<string, string> Values { get; init; } = new Dictionary<string, string>();

    /// <summary>Staff-written text, used instead of a template when the kind is <see cref="MessageKindConstants.Custom"/>.</summary>
    public string? CustomSubject { get; init; }

    public string? CustomBody { get; init; }

    public string? RelatedEntityType { get; init; }

    public Guid? RelatedEntityId { get; init; }

    /// <summary>Stops the same reminder being queued twice. The channel is added to it.</summary>
    public string? DedupeKey { get; init; }
}

/// <summary>What happened for one channel of one request.</summary>
public sealed record OutboundResult(MessageChannelConstants Channel, MessageOutcomeConstants Outcome, Guid? MessageId, string? To, string? Reason = null);

public interface IMessageOutbox
{
    /// <summary>
    /// Writes one outbox row per allowed channel and, when the message is due and messaging is on, hands it to the sender at once.
    /// Never throws for a recipient problem; the answer says what was and was not queued.
    /// </summary>
    Task<IReadOnlyList<OutboundResult>> Send(OutboundRequest request);

    /// <summary>
    /// Sends one stored message through its channel's sender and records the outcome. <paramref name="liveBody"/> is the real
    /// text of a message whose stored body hides a secret link; without it the stored body is sent.
    /// </summary>
    Task Deliver(DbEntity.Message message, string? liveBody = null);
}

/// <summary>
/// The one place a message is composed, checked and written. Consent, quiet hours and the daily text caps are decided here so
/// every caller (reminders, requests, a staff composing a one-off) gets the same rules. Acts as the system: callers do their
/// own authorisation.
/// </summary>
/// <remarks>
/// Messages that carry a secret link (<see cref="SecretKinds"/>) are stored with the link replaced by
/// <see cref="MessageRenderer.RedactedLink"/> and are sent once, at once, from memory: the outbox never holds a usable
/// reset, reference or packet link. Security kinds also ignore quiet hours, opt-outs and the caps.
/// </remarks>
[ScopedLifetime]
public class MessageOutbox : ServiceBase, IMessageOutbox
{
    public const int MaxAttempts = 3;

    internal static readonly MessageKindConstants[] SecretKinds =
        [MessageKindConstants.PasswordReset, MessageKindConstants.ReferenceRequest, MessageKindConstants.PacketLink];

    /// <summary>Kinds that go out regardless of preferences, quiet hours and caps.</summary>
    internal static readonly MessageKindConstants[] ExemptKinds =
        [.. SecretKinds, MessageKindConstants.StaffAlert];

    private readonly IEmailSender _email;
    private readonly ISmsSender _sms;
    private readonly MessagingSettings _settings;

    public MessageOutbox(IServiceConfiguration serviceConfiguration, IEmailSender email, ISmsSender sms, MessagingSettings settings)
        : base(serviceConfiguration)
    {
        _email = email.ThrowIfArgumentNull();
        _sms = sms.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
    }

    /// <summary>True for a failure that means the sender is not set up, which is fixed in settings and not worth an alert per message.</summary>
    public static bool IsConfigurationFailure(string? error)
        => error is not null && (error.Contains("not configured", StringComparison.OrdinalIgnoreCase) || error.Contains("not built", StringComparison.OrdinalIgnoreCase));

    public static bool IsSecret(MessageKindConstants kind) => SecretKinds.Contains(kind);

    public static bool IsExempt(MessageKindConstants kind) => ExemptKinds.Contains(kind);

    public async Task<IReadOnlyList<OutboundResult>> Send(OutboundRequest request)
    {
        request.ThrowIfArgumentNull();

        var now = _dateService.CurrentDate;
        var exempt = IsExempt(request.Kind);
        var recipient = await ResolveRecipient(request);
        var results = new List<OutboundResult>();

        foreach (var channel in request.Channels.Distinct())
        {
            var to = channel == MessageChannelConstants.Sms ? recipient.Phone : recipient.Email;
            var shown = channel == MessageChannelConstants.Sms ? PhoneNumber.Mask(to) : to;

            if (channel == MessageChannelConstants.Sms && !_settings.SmsEnabled)
            {
                results.Add(new(channel, MessageOutcomeConstants.ChannelOff, null, shown, "Texting is switched off."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(to))
            {
                results.Add(new(channel, MessageOutcomeConstants.NoAddress, null, null, channel == MessageChannelConstants.Sms ? "There is no usable phone number." : "There is no email address."));
                continue;
            }

            if (!exempt && recipient.Clinician is not null && !AllowedByPreference(recipient.Preference, channel))
            {
                results.Add(new(channel, MessageOutcomeConstants.OptedOut, null, shown, channel == MessageChannelConstants.Sms ? "They have not agreed to texts." : "They turned emails off."));
                continue;
            }

            var dedupeKey = request.DedupeKey is null ? null : Clip($"{request.DedupeKey}:{channel}", DbEntity.Message.MaxLengthValues.DedupeKey);
            if (dedupeKey is not null && await _context.Message.AnyAsync(x => x.DedupeKey == dedupeKey))
            {
                results.Add(new(channel, MessageOutcomeConstants.Duplicate, null, shown));
                continue;
            }

            if (channel == MessageChannelConstants.Sms && !exempt && await SmsCapReached(recipient.Clinician?.Id, now))
            {
                results.Add(new(channel, MessageOutcomeConstants.LimitReached, null, shown, "The daily text limit was reached."));
                continue;
            }

            var template = await FindTemplate(request, channel);
            if (template is null)
            {
                results.Add(new(channel, MessageOutcomeConstants.NoTemplate, null, shown, "There is no active template."));
                continue;
            }

            var values = BuildValues(request, recipient);
            var live = Compose(request, channel, template, values);
            var stored = IsSecret(request.Kind) ? Compose(request, channel, template, Redacted(values)) : live;

            var message = new DbEntity.Message
            {
                Channel = channel,
                Kind = request.Kind,
                ClinicianId = recipient.Clinician?.Id,
                StaffUserId = request.StaffUserId,
                ToAddress = to,
                Subject = stored.Subject,
                Body = stored.Body,
                TemplateKey = request.TemplateKey,
                Status = MessageStatusConstants.Queued,
                QueuedTimestamp = now,
                SendAfterTimestamp = SendAfter(request, recipient, exempt, now),
                Segments = channel == MessageChannelConstants.Sms ? PhoneNumber.Segments(live.Body) : 0,
                RelatedEntityType = request.RelatedEntityType,
                RelatedEntityId = request.RelatedEntityId,
                DedupeKey = dedupeKey,
            };
            _context.Message.Add(message);
            await _context.SaveChangesAsync();

            if (_settings.Enabled && message.SendAfterTimestamp <= now)
                await Deliver(message, IsSecret(request.Kind) ? live.Body : null);

            results.Add(new(channel, MessageOutcomeConstants.Queued, message.Id, shown));
        }

        return results;
    }

    public async Task Deliver(DbEntity.Message message, string? liveBody = null)
    {
        message.ThrowIfArgumentNull();
        var now = _dateService.CurrentDate;
        var secret = IsSecret(message.Kind);

        // Consent can change between queueing and sending (a STOP reply); the newest answer wins.
        if (!IsExempt(message.Kind) && message.ClinicianId is { } clinicianId)
        {
            var preference = await _context.ContactPreference.AsNoTracking().FirstOrDefaultAsync(x => x.ClinicianId == clinicianId);
            if (!AllowedByPreference(preference, message.Channel))
            {
                message.Status = MessageStatusConstants.OptedOut;
                await _context.SaveChangesAsync();
                return;
            }
        }

        var body = liveBody ?? message.Body;
        if (string.IsNullOrWhiteSpace(body) || message.BodyPurgedTimestamp is not null || (secret && liveBody is null))
        {
            message.Status = MessageStatusConstants.Failed;
            message.Error = "The message text is no longer stored.";
            await _context.SaveChangesAsync();
            return;
        }

        SendResult result;
        try
        {
            result = message.Channel == MessageChannelConstants.Sms
                ? await _sms.Send(new SmsEnvelope(message.ToAddress, body))
                : await _email.Send(new EmailEnvelope(message.ToAddress, message.Subject ?? string.Empty, body));
        }
        catch (Exception ex)
        {
            // Senders must not throw; if one does it is a failed send, never a lost message.
            _logger.LogError(ex, "Sender threw for message {MessageId}", message.Id);
            result = SendResult.Rejected("The sender failed unexpectedly.");
        }

        message.AttemptCount++;
        switch (result.Outcome)
        {
            case SendOutcome.Accepted:
                message.Status = MessageStatusConstants.Sent;
                message.ProviderMessageId = result.ProviderMessageId;
                message.SentTimestamp = now;
                message.Error = null;
                if (result.Segments > 0) message.Segments = result.Segments;
                break;

            case SendOutcome.NotConfigured:
                message.Status = MessageStatusConstants.Failed;
                message.Error = Clip(result.Error ?? "The sender is not configured.", DbEntity.Message.MaxLengthValues.Error);
                break;

            default:
                message.Error = Clip(result.Error ?? "The provider rejected the message.", DbEntity.Message.MaxLengthValues.Error);
                if (secret || message.AttemptCount >= MaxAttempts)
                {
                    message.Status = MessageStatusConstants.Failed;
                }
                else
                {
                    message.Status = MessageStatusConstants.Queued;
                    message.SendAfterTimestamp = now.AddMinutes(Math.Pow(2, message.AttemptCount));
                }

                break;
        }

        await _context.SaveChangesAsync();
    }

    // ----------------------------------------------------------------------------------------- recipient

    private sealed record Recipient(DbEntity.Clinician? Clinician, DbEntity.ContactPreference? Preference, string? Email, string? Phone, string Name, string? State);

    private async Task<Recipient> ResolveRecipient(OutboundRequest request)
    {
        if (request.ClinicianId is { } clinicianId)
        {
            var clinician = await _context.Clinician.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == clinicianId && x.DeletedAt == null && x.IsActive);
            if (clinician is not null)
            {
                var preference = await _context.ContactPreference.AsNoTracking().FirstOrDefaultAsync(x => x.ClinicianId == clinicianId);
                var state = await _context.Credential.AsNoTracking()
                    .Where(x => x.ClinicianId == clinicianId && x.DeletedAt == null && x.Type == CredentialTypeConstants.StateLicense && x.IssuingState != null)
                    .OrderBy(x => x.CreatedTimestamp)
                    .Select(x => x.IssuingState)
                    .FirstOrDefaultAsync();
                return new(clinician, preference, clinician.Email, PhoneNumber.ToE164(clinician.Phone), $"{clinician.FirstName} {clinician.LastName}".Trim(), state);
            }
        }

        if (request.StaffUserId is { } staffId)
        {
            var staff = await _context.StaffUser.AsNoTracking().FirstOrDefaultAsync(x => x.Id == staffId && x.IsActive);
            if (staff is not null) return new(null, null, staff.Email, null, staff.DisplayName, null);
        }

        return new(null, null, request.ToEmail?.Trim(), null, string.Empty, null);
    }

    private static bool AllowedByPreference(DbEntity.ContactPreference? preference, MessageChannelConstants channel)
        => channel == MessageChannelConstants.Sms
            ? preference is { SmsOptIn: true }
            : preference?.EmailOptIn ?? true;

    private async Task<bool> SmsCapReached(Guid? clinicianId, DateTime now)
    {
        var dayStart = now.Date;
        var today = _context.Message.Where(x => x.Channel == MessageChannelConstants.Sms
            && x.QueuedTimestamp >= dayStart && x.Status != MessageStatusConstants.OptedOut && !ExemptKinds.Contains(x.Kind));

        if (await today.CountAsync() >= _settings.DailySmsCap) return true;
        return clinicianId is { } id && await today.CountAsync(x => x.ClinicianId == id) >= _settings.ClinicianDailySmsCap;
    }

    private DateTime SendAfter(OutboundRequest request, Recipient recipient, bool exempt, DateTime now)
    {
        if (exempt || recipient.Clinician is null) return now;

        var zone = MessageRenderer.Zone(
            recipient.Clinician.TimeZone ?? MessageRenderer.ZoneForState(recipient.State),
            _settings.DefaultTimeZone);
        return MessageRenderer.NextAllowed(now, zone, _settings.QuietHoursEndLocalHour, _settings.QuietHoursStartLocalHour);
    }

    // ----------------------------------------------------------------------------------------- composing

    private sealed record Composed(string? Subject, string Body);

    private async Task<TemplateDefinition?> FindTemplate(OutboundRequest request, MessageChannelConstants channel)
    {
        if (request.Kind == MessageKindConstants.Custom)
        {
            if (string.IsNullOrWhiteSpace(request.CustomBody)) return null;
            return new TemplateDefinition(MessageTemplateDefaults.Custom, channel, "Written by staff",
                EscapeBraces(request.CustomSubject ?? "A message from Credential Vault"), EscapeBraces(request.CustomBody), []);
        }

        var key = request.TemplateKey;
        var row = await _context.MessageTemplate.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == key && x.Channel == channel);

        var builtIn = MessageTemplateDefaults.Find(key, channel);
        if (row is not null)
            return row.IsActive ? new TemplateDefinition(key, channel, string.Empty, row.Subject ?? string.Empty, row.Body, builtIn?.Placeholders ?? []) : null;

        return builtIn;
    }

    private Dictionary<string, string> BuildValues(OutboundRequest request, Recipient recipient)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["siteName"] = ConfigHelper.SiteName,
            ["signOff"] = MessageTemplateDefaults.SignOffText,
            ["name"] = recipient.Name,
            ["firstName"] = recipient.Clinician?.FirstName ?? recipient.Name,
            ["clinicianName"] = recipient.Clinician is null ? string.Empty : recipient.Name,
        };

        foreach (var (key, value) in request.Values) values[key] = value;
        return values;
    }

    private static Dictionary<string, string> Redacted(Dictionary<string, string> values)
    {
        var copy = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase) { ["link"] = MessageRenderer.RedactedLink };
        return copy;
    }

    private Composed Compose(OutboundRequest request, MessageChannelConstants channel, TemplateDefinition template,
        Dictionary<string, string> values)
    {
        var body = MessageRenderer.Render(template.Body, values);
        var subject = channel == MessageChannelConstants.Email ? MessageRenderer.Render(template.Subject, values) : null;
        if (subject is not null && request.Kind == MessageKindConstants.Custom) subject = UnescapeBraces(subject);

        // A one-off from staff is escaped on the way in and unescaped here, so braces typed by a person survive.
        if (request.Kind == MessageKindConstants.Custom) body = UnescapeBraces(body);

        if (channel == MessageChannelConstants.Sms)
            return new(null, MessageRenderer.ForSms(body, ConfigHelper.SiteName));

        if (!IsExempt(request.Kind))
            body = MessageRenderer.WithEmailFooter(body, _settings.PostalAddress, $"{_settings.PublicUrl.TrimEnd('/')}/me/settings");

        return new(subject, body);
    }

    private static string EscapeBraces(string text) => text.Replace("{{", "\u0001").Replace("}}", "\u0002");

    private static string UnescapeBraces(string text) => text.Replace("\u0001", "{{").Replace("\u0002", "}}");

    private static string Clip(string value, int max) => value.Length <= max ? value : value[..max];
}
