using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests;

/// <summary>
/// Hand-written fake for the notification seam (standards.md section 24: fakes over mocks). Records what it was asked and
/// never throws, the same contract the real seam keeps.
/// </summary>
public sealed class FakeNotificationService : INotificationService
{
    public List<(string Email, string Token)> ResetTokens { get; } = [];
    public List<(string Email, string RefereeName, string Token)> ReferenceRequests { get; } = [];
    public List<(AlertTypeConstants Type, string Message)> Alerts { get; } = [];

    public Task SendPasswordReset(string email, string displayName, string rawToken, DateTime expiresAt)
    {
        ResetTokens.Add((email, rawToken));
        return Task.CompletedTask;
    }

    public Task SendReferenceRequest(Guid referenceRequestId, string email, string refereeName, string clinicianName, string rawToken, DateTime expiresAt)
    {
        ReferenceRequests.Add((email, refereeName, rawToken));
        return Task.CompletedTask;
    }

    public Task SendAlert(AlertTypeConstants type, string message)
    {
        Alerts.Add((type, message));
        return Task.CompletedTask;
    }

    public List<(Guid ClinicianId, Guid CredentialId, string DedupeKey)> Reminders { get; } = [];
    public List<(Guid ClinicianId, Guid AssignmentId, IReadOnlyList<string> Items)> MissingItems { get; } = [];
    public List<(string Email, string Token)> PacketLinks { get; } = [];

    private static readonly IReadOnlyList<OutboundResult> None = [];

    public Task<IReadOnlyList<OutboundResult>> SendRenewalReminder(Guid clinicianId, Guid credentialId, string dedupeKey)
    {
        Reminders.Add((clinicianId, credentialId, dedupeKey));
        return Task.FromResult(None);
    }

    public Task<IReadOnlyList<OutboundResult>> SendMissingItemsRequest(Guid clinicianId, Guid assignmentId, string facility, DateTime startDate, IReadOnlyList<string> items)
    {
        MissingItems.Add((clinicianId, assignmentId, items));
        return Task.FromResult(None);
    }

    public Task<IReadOnlyList<OutboundResult>> SendChecklistRequest(Guid clinicianId, Guid checklistAssignmentId, string checklistName) => Task.FromResult(None);

    public Task<IReadOnlyList<OutboundResult>> SendAttestationRequest(Guid clinicianId, Guid attestationId, string attestationName) => Task.FromResult(None);

    public Task<IReadOnlyList<OutboundResult>> SendScreeningInvite(Guid clinicianId, Guid screeningOrderId, string screeningName, string vendorUrl) => Task.FromResult(None);

    public Task<IReadOnlyList<OutboundResult>> SendPacketLink(string toEmail, string clinicianName, string senderName, string rawToken, DateTime expiresAt)
    {
        PacketLinks.Add((toEmail, rawToken));
        return Task.FromResult(None);
    }
}

/// <summary>Records every email and text it is given and answers with a chosen outcome. Never throws.</summary>
public sealed class RecordingSenders : Nullref.CredentialVault.Integrations.Messaging.Services.IEmailSender, Nullref.CredentialVault.Integrations.Messaging.Services.ISmsSender
{
    public List<Nullref.CredentialVault.Integrations.Messaging.Models.EmailEnvelope> Emails { get; } = [];
    public List<Nullref.CredentialVault.Integrations.Messaging.Models.SmsEnvelope> Texts { get; } = [];

    public Nullref.CredentialVault.Integrations.Messaging.Models.SendResult Answer { get; set; } = Nullref.CredentialVault.Integrations.Messaging.Models.SendResult.Ok("sim-test", 1);

    public Task<Nullref.CredentialVault.Integrations.Messaging.Models.SendResult> Send(Nullref.CredentialVault.Integrations.Messaging.Models.EmailEnvelope email)
    {
        Emails.Add(email);
        return Task.FromResult(Answer);
    }

    public Task<Nullref.CredentialVault.Integrations.Messaging.Models.SendResult> Send(Nullref.CredentialVault.Integrations.Messaging.Models.SmsEnvelope sms)
    {
        Texts.Add(sms);
        return Task.FromResult(Answer);
    }
}

/// <summary>Keeps documents in memory.</summary>
public sealed class InMemoryDocumentStore : IDocumentStore
{
    private readonly Dictionary<string, byte[]> _files = [];

    public void Put(string key, byte[] content) => _files[key] = content;

    public Task<string> Save(Guid clinicianId, string extension, byte[] content, CancellationToken cancellationToken = default)
    {
        var key = $"{clinicianId:N}/{_files.Count}{extension}";
        _files[key] = content;
        return Task.FromResult(key);
    }

    public Task<byte[]?> Read(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(_files.TryGetValue(key, out var bytes) ? bytes : null);

    public Task Replace(string key, byte[] content, CancellationToken cancellationToken = default)
    {
        _files[key] = content;
        return Task.CompletedTask;
    }

    public Task Delete(string key, CancellationToken cancellationToken = default)
    {
        _files.Remove(key);
        return Task.CompletedTask;
    }
}
