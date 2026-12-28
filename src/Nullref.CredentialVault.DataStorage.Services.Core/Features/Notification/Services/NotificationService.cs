using System.Text.RegularExpressions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;

public interface INotificationService
{
    Task SendPasswordReset(string email, string displayName, string rawToken, DateTime expiresAt);

    /// <summary>Emails a referee their private link. The raw token is the secret in that link.</summary>
    Task SendReferenceRequest(Guid referenceRequestId, string email, string refereeName, string clinicianName, string rawToken, DateTime expiresAt);

    /// <summary>Tells staff an alert was raised. Best effort: a failure here never undoes the alert.</summary>
    Task SendAlert(AlertTypeConstants type, string message);

    /// <summary>
    /// Tells a clinician a credential is about to expire (email, and a text if they agreed to texts). <paramref name="dedupeKey"/>
    /// makes a repeat of the same window a no-op.
    /// </summary>
    Task<IReadOnlyList<OutboundResult>> SendRenewalReminder(Guid clinicianId, Guid credentialId, string dedupeKey);

    /// <summary>Lists what an assignment still needs from the clinician.</summary>
    Task<IReadOnlyList<OutboundResult>> SendMissingItemsRequest(Guid clinicianId, Guid assignmentId, string facility, DateTime startDate, IReadOnlyList<string> items);

    Task<IReadOnlyList<OutboundResult>> SendChecklistRequest(Guid clinicianId, Guid checklistAssignmentId, string checklistName);

    Task<IReadOnlyList<OutboundResult>> SendAttestationRequest(Guid clinicianId, Guid attestationId, string attestationName);

    Task<IReadOnlyList<OutboundResult>> SendScreeningInvite(Guid clinicianId, Guid screeningOrderId, string screeningName, string vendorUrl);

    /// <summary>Emails a facility contact a packet link. The raw token is the secret in that link.</summary>
    Task<IReadOnlyList<OutboundResult>> SendPacketLink(string toEmail, string clinicianName, string senderName, string rawToken, DateTime expiresAt);
}

/// <summary>
/// Renders a template and writes the message to the outbox (<see cref="IMessageOutbox"/>). Keeps the signatures the callers
/// already use. Best effort throughout: a problem with a message is logged and returned, never thrown into the request that
/// asked for it (a reset still answers the same whether or not the email could be sent).
/// </summary>
[ScopedLifetime]
public class NotificationService : ServiceBase, INotificationService
{
    private static readonly MessageChannelConstants[] EmailOnly = [MessageChannelConstants.Email];
    private static readonly MessageChannelConstants[] EmailAndText = [MessageChannelConstants.Email, MessageChannelConstants.Sms];

    private readonly IMessageOutbox _outbox;
    private readonly MessagingSettings _settings;

    public NotificationService(IServiceConfiguration serviceConfiguration, IMessageOutbox outbox, MessagingSettings settings)
        : base(serviceConfiguration)
    {
        _outbox = outbox.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
    }

    private string Url(string path) => _settings.PublicUrl.TrimEnd('/') + path;

    public async Task SendPasswordReset(string email, string displayName, string rawToken, DateTime expiresAt)
    {
        var minutes = Math.Max(1, (int)Math.Round((expiresAt - _dateService.CurrentDate).TotalMinutes));
        await Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.PasswordReset,
            TemplateKey = MessageTemplateDefaults.PasswordReset,
            Channels = EmailOnly,
            ToEmail = email,
            Values = new Dictionary<string, string>
            {
                ["name"] = displayName,
                ["minutes"] = minutes.ToString(),
                ["link"] = Url($"/reset-password?token={Uri.EscapeDataString(rawToken)}&email={Uri.EscapeDataString(email)}"),
            },
        }));
    }

    public async Task SendReferenceRequest(Guid referenceRequestId, string email, string refereeName, string clinicianName, string rawToken, DateTime expiresAt)
    {
        await Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.ReferenceRequest,
            TemplateKey = MessageTemplateDefaults.ReferenceRequest,
            Channels = EmailOnly,
            ToEmail = email,
            Values = new Dictionary<string, string>
            {
                ["name"] = refereeName,
                ["clinicianName"] = clinicianName,
                ["expires"] = expiresAt.ToString("MMM d, yyyy"),
                ["link"] = Url($"/r/{Uri.EscapeDataString(rawToken)}"),
            },
            RelatedEntityType = nameof(DbEntity.ReferenceRequest),
            RelatedEntityId = referenceRequestId,
        }));
    }

    public async Task SendAlert(AlertTypeConstants type, string message)
    {
        // A failed message raises an alert; messaging staff about that alert could fail the same way and loop.
        if (type == AlertTypeConstants.MessageFailed) return;

        try
        {
            var staff = await _context.StaffUser.AsNoTracking()
                .Where(x => x.IsActive && (x.Role == StaffRoleConstants.Admin || x.Role == StaffRoleConstants.Credentialer))
                .Select(x => x.Id)
                .ToListAsync();

            foreach (var id in staff)
                await Safely(() => _outbox.Send(new OutboundRequest
                {
                    Kind = MessageKindConstants.StaffAlert,
                    TemplateKey = MessageTemplateDefaults.StaffAlert,
                    Channels = EmailOnly,
                    StaffUserId = id,
                    Values = new Dictionary<string, string>
                    {
                        ["alertType"] = Spaced(type.ToString()),
                        ["message"] = message,
                        ["link"] = Url("/staff/alerts"),
                    },
                }));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Alert {Type} could not be sent to staff", type);
        }
    }

    public async Task<IReadOnlyList<OutboundResult>> SendRenewalReminder(Guid clinicianId, Guid credentialId, string dedupeKey)
    {
        var credential = await _context.Credential.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == credentialId && x.ClinicianId == clinicianId && x.DeletedAt == null);
        if (credential?.ExpiryDate is not { } expiry) return [];

        var days = Math.Max(0, (expiry.Date - _dateService.CurrentDate.Date).Days);
        return await Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.RenewalReminder,
            TemplateKey = MessageTemplateDefaults.RenewalReminder,
            Channels = EmailAndText,
            ClinicianId = clinicianId,
            Values = new Dictionary<string, string>
            {
                ["credential"] = NotificationValues.CredentialName(credential),
                ["expires"] = expiry.ToString("MMM d, yyyy"),
                ["days"] = days.ToString(),
                ["link"] = Url("/me"),
            },
            RelatedEntityType = nameof(DbEntity.Credential),
            RelatedEntityId = credentialId,
            DedupeKey = dedupeKey,
        }));
    }

    public Task<IReadOnlyList<OutboundResult>> SendMissingItemsRequest(Guid clinicianId, Guid assignmentId, string facility, DateTime startDate, IReadOnlyList<string> items)
        => Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.MissingItemsRequest,
            TemplateKey = MessageTemplateDefaults.MissingItems,
            Channels = EmailAndText,
            ClinicianId = clinicianId,
            Values = new Dictionary<string, string>
            {
                ["facility"] = facility,
                ["startDate"] = startDate.ToString("MMM d, yyyy"),
                ["items"] = string.Join("\n", items.Select(x => "- " + x)),
                ["count"] = items.Count.ToString(),
                ["link"] = Url("/me"),
            },
            RelatedEntityType = "Assignment",
            RelatedEntityId = assignmentId,
        }));

    public Task<IReadOnlyList<OutboundResult>> SendChecklistRequest(Guid clinicianId, Guid checklistAssignmentId, string checklistName)
        => Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.ChecklistRequest,
            TemplateKey = MessageTemplateDefaults.ChecklistRequest,
            Channels = EmailAndText,
            ClinicianId = clinicianId,
            Values = new Dictionary<string, string> { ["checklist"] = checklistName, ["link"] = Url("/me") },
            RelatedEntityType = "ChecklistAssignment",
            RelatedEntityId = checklistAssignmentId,
        }));

    public Task<IReadOnlyList<OutboundResult>> SendAttestationRequest(Guid clinicianId, Guid attestationId, string attestationName)
        => Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.AttestationRequest,
            TemplateKey = MessageTemplateDefaults.AttestationRequest,
            Channels = EmailAndText,
            ClinicianId = clinicianId,
            Values = new Dictionary<string, string> { ["attestation"] = attestationName, ["link"] = Url("/me") },
            RelatedEntityType = "AttestationTemplate",
            RelatedEntityId = attestationId,
        }));

    public Task<IReadOnlyList<OutboundResult>> SendScreeningInvite(Guid clinicianId, Guid screeningOrderId, string screeningName, string vendorUrl)
        => Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.ScreeningInvite,
            TemplateKey = MessageTemplateDefaults.ScreeningInvite,
            Channels = EmailAndText,
            ClinicianId = clinicianId,
            Values = new Dictionary<string, string> { ["screening"] = screeningName, ["link"] = vendorUrl },
            RelatedEntityType = "ScreeningOrder",
            RelatedEntityId = screeningOrderId,
        }));

    public Task<IReadOnlyList<OutboundResult>> SendPacketLink(string toEmail, string clinicianName, string senderName, string rawToken, DateTime expiresAt)
        => Safely(() => _outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.PacketLink,
            TemplateKey = MessageTemplateDefaults.PacketLink,
            Channels = EmailOnly,
            ToEmail = toEmail,
            Values = new Dictionary<string, string>
            {
                ["clinicianName"] = clinicianName,
                ["senderName"] = senderName,
                ["expires"] = expiresAt.ToString("MMM d, yyyy"),
                ["link"] = Url($"/p/{Uri.EscapeDataString(rawToken)}"),
            },
        }));

    private async Task<IReadOnlyList<OutboundResult>> Safely(Func<Task<IReadOnlyList<OutboundResult>>> send)
    {
        try
        {
            return await send();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "A message could not be queued");
            return [];
        }
    }

    private static string Spaced(string pascal) => Regex.Replace(pascal, "(?<=[a-z0-9])(?=[A-Z])", " ");
}

/// <summary>Words for a credential inside a message.</summary>
public static partial class NotificationValues
{
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex Boundary();

    /// <summary>E.g. <c>State License TX 12345</c>; the type's name with spaces, then state and number when there are any.</summary>
    public static string CredentialName(DbEntity.Credential credential)
    {
        var parts = new List<string> { Boundary().Replace(credential.Type.ToString(), " ") };
        if (!string.IsNullOrWhiteSpace(credential.IssuingState)) parts.Add(credential.IssuingState);
        if (!string.IsNullOrWhiteSpace(credential.Number)) parts.Add(credential.Number);
        return string.Join(" ", parts);
    }
}
