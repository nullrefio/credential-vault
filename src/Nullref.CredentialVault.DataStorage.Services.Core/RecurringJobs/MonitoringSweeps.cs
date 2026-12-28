using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.Licensing.Nursys;
using Nullref.CredentialVault.Integrations.Licensing.Services;
using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.Integrations.NpiData.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Services;
using Nullref.CredentialVault.Integrations.Messaging.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;

public interface IMonitoringSweeps
{
    /// <summary>Recomputes statuses for dated credentials, raises the 90/60/30/7-day and expired alerts, then rechecks the readiness of every open assignment. Returns alerts raised.</summary>
    Task<int> RunExpirySweep();

    /// <summary>Reads NpiData's change feed for our clinicians, re-runs their checks and raises alerts. Returns alerts raised.</summary>
    Task<int> RunChangeFeedSweep();

    /// <summary>
    /// Sends queued messages that are due (after quiet hours, or waiting to retry), advances simulated Sent messages to Delivered
    /// or Bounced, and raises a <c>MessageFailed</c> alert for each message that failed or bounced. Returns alerts raised.
    /// </summary>
    Task<int> RunMessageDeliverySweep();

    /// <summary>Writes today's Insights snapshot (overall and per brand) unless it is already there. Returns the rows written; raises no alerts.</summary>
    Task<int> RunMetricSnapshotSweep();

    /// <summary>
    /// Enrolls nurse licenses that Nursys confirmed in e-Notify, withdraws the ones whose license was removed, reads the change notices
    /// and, for each, records a finding on the license (discipline) or re-checks it (status change). Returns alerts raised.
    /// </summary>
    Task<int> RunNursysSweep();

    /// <summary>Asks the screening vendor where each open background check and drug screen stands and moves it along. Returns the number that changed.</summary>
    Task<int> RunScreeningSweep();

    /// <summary>Pushes clinicians' standing to HireHub (everyone about once a day, otherwise those whose standing changed). Returns the number pushed; raises no alerts.</summary>
    Task<int> RunIntegrationPushSweep();

    /// <summary>Asks each facility's vendor management system where the open submissions stand and records the change. Returns the number that changed.</summary>
    Task<int> RunVmsSweep();
}

/// <summary>
/// The two monitoring sweeps as plain methods (standards section 22: sweeps can be plain service methods first), so tests call
/// them directly and <see cref="MonitoringWorker"/> only owns the timing. They act as the system, not as a caller, so they
/// do no caller check and are never exposed through the API.
/// </summary>
[ScopedLifetime]
public class MonitoringSweeps : ServiceBase, IMonitoringSweeps
{
    public const string FeedCursorName = "npi-changes";
    public const int FeedPageSize = 500;
    public const int FeedNpiBatchSize = 5000;

    /// <summary>Alert brackets in days, tightest first.</summary>
    internal static readonly (int Days, AlertTypeConstants Type)[] Brackets =
    [
        (7, AlertTypeConstants.Expiring7Days),
        (30, AlertTypeConstants.Expiring30Days),
        (60, AlertTypeConstants.Expiring60Days),
        (90, AlertTypeConstants.Expiring90Days),
    ];

    /// <summary>Days before expiry at which the clinician is reminded, tightest first. One reminder per window.</summary>
    internal static readonly int[] ReminderWindows = [7, 14, 30, 60];

    private sealed record Watched(Guid Id, string Name);

    private readonly ICredentialStatusService _status;
    private readonly AlertService _alerts;
    private readonly ExclusionCheckService _exclusions;
    private readonly VerificationService _verification;
    private readonly INpiDataGateway _npiData;
    private readonly INotificationService _notifications;
    private readonly IMessageOutbox _outbox;
    private readonly MessagingSettings _messaging;
    private readonly IAssignmentReadinessService _readiness;
    private readonly IInsightService _insights;
    private readonly INursysGateway _nursys;
    private readonly IScreeningOrderService _screening;
    private readonly IIntegrationService _integrations;
    private readonly IVmsService _vms;

    public const int DeliveryBatchSize = 100;

    public MonitoringSweeps(IServiceConfiguration serviceConfiguration, ICredentialStatusService status, AlertService alerts,
        ExclusionCheckService exclusions, VerificationService verification, INpiDataGateway npiData, INotificationService notifications,
        IMessageOutbox outbox, MessagingSettings messaging, IAssignmentReadinessService readiness, IInsightService insights, INursysGateway nursys,
        IScreeningOrderService screening, IIntegrationService integrations, IVmsService vms)
        : base(serviceConfiguration)
    {
        _nursys = nursys.ThrowIfArgumentNull();
        _integrations = integrations.ThrowIfArgumentNull();
        _vms = vms.ThrowIfArgumentNull();
        _screening = screening.ThrowIfArgumentNull();
        _readiness = readiness.ThrowIfArgumentNull();
        _insights = insights.ThrowIfArgumentNull();
        _outbox = outbox.ThrowIfArgumentNull();
        _messaging = messaging.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _status = status.ThrowIfArgumentNull();
        _alerts = alerts.ThrowIfArgumentNull();
        _exclusions = exclusions.ThrowIfArgumentNull();
        _verification = verification.ThrowIfArgumentNull();
        _npiData = npiData.ThrowIfArgumentNull();
    }

    /// <summary>
    /// Only the tightest bracket the credential is in raises, so a credential added with 20 days left gets a 30-day alert,
    /// not 90, 60 and 30 at once. The expiry date is part of the key, so a renewal starts the cycle again.
    /// </summary>
    internal static (AlertTypeConstants Type, string Key)? AlertFor(DateTime expiry, DateTime now, Guid credentialId)
    {
        var days = (expiry.Date - now.Date).Days;
        var stamp = expiry.ToString("yyyyMMdd");

        if (days < 0) return (AlertTypeConstants.Expired, $"exp:{credentialId}:{stamp}:expired");

        foreach (var (limit, type) in Brackets)
            if (days <= limit) return (type, $"exp:{credentialId}:{stamp}:{limit}");

        return null;
    }

    /// <summary>
    /// The reminder window a credential is in (60, 30, 14 or 7 days, tightest first) and its dedupe key, or null when it is
    /// further out than 60 days or already expired (an expired credential gets an alert, not a reminder). The expiry date is
    /// part of the key, so a renewal starts the cycle again.
    /// </summary>
    internal static (int Window, string Key)? ReminderFor(DateTime expiry, DateTime now, Guid credentialId)
    {
        var days = (expiry.Date - now.Date).Days;
        if (days < 0) return null;

        foreach (var window in ReminderWindows)
            if (days <= window) return (window, $"rem:{credentialId}:{expiry:yyyyMMdd}:{window}");

        return null;
    }

    public async Task<int> RunExpirySweep()
    {
        var now = _dateService.CurrentDate;
        var horizon = now.Date.AddDays(Brackets.Max(x => x.Days) + 1);

        var due = await _context.Credential
            .AsNoTracking()
            .Where(x => x.DeletedAt == null && x.Clinician.DeletedAt == null && x.Clinician.IsActive)
            .Where(x => x.ExpiryDate != null && x.ExpiryDate < horizon)
            .Select(x => new { x.Id, x.ClinicianId, x.Type, x.Number, x.ExpiryDate, x.Status, x.Clinician.LastName, x.Clinician.FirstName })
            .ToListAsync();

        var raised = 0;
        foreach (var item in due)
        {
            try
            {
                // Status depends on the date as well as on verifications, so it is recomputed here.
                await _status.Recompute(item.Id);

                // The clinician hears about it too; consent, quiet hours and the one-per-window rule are the outbox's job.
                if (ReminderFor(item.ExpiryDate!.Value, now, item.Id) is { } reminder)
                    await _notifications.SendRenewalReminder(item.ClinicianId, item.Id, reminder.Key);

                if (AlertFor(item.ExpiryDate!.Value, now, item.Id) is not { } alert) continue;

                var what = item.Type.ToString() + (string.IsNullOrWhiteSpace(item.Number) ? string.Empty : $" {item.Number}");
                var message = alert.Type == AlertTypeConstants.Expired
                    ? $"{item.FirstName} {item.LastName}: {what} expired on {item.ExpiryDate:yyyy-MM-dd}."
                    : $"{item.FirstName} {item.LastName}: {what} expires on {item.ExpiryDate:yyyy-MM-dd}.";

                if (await _alerts.Raise(item.ClinicianId, item.Id, alert.Type, message, alert.Key)) raised++;
            }
            catch (Exception ex)
            {
                // One bad row must not stop the rest of the sweep.
                _logger.LogError(ex, "Expiry sweep failed for credential {CredentialId}", item.Id);
            }
        }

        // Time passing moves assignments too (a start date draws near, a credential lapses), so every open one is checked daily.
        try
        {
            await _readiness.RecomputeAll();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Assignment readiness sweep failed");
        }

        return raised;
    }

    public Task<int> RunMetricSnapshotSweep() => _insights.CaptureSnapshots();

    public Task<int> RunScreeningSweep() => _screening.Advance();

    public Task<int> RunVmsSweep() => _vms.Advance();

    public async Task<int> RunIntegrationPushSweep() => (await _integrations.RunStandingPush(onlyIfEnabled: true)).Pushed;

    public async Task<int> RunNursysSweep()
    {
        var now = _dateService.CurrentDate;
        var rows = await _context.NursysEnrollment
            .Include(x => x.Credential)
            .Include(x => x.Clinician)
            .Where(x => x.Status == NursysEnrollmentStatusConstants.Requested || x.Status == NursysEnrollmentStatusConstants.Enrolled)
            .ToListAsync();

        NursysLookup Lookup(DbEntity.NursysEnrollment x) => new(
            x.Credential.Number ?? string.Empty, x.Credential.IssuingState ?? string.Empty, x.Clinician.LastName,
            NursysRules.Kind(x.Clinician.Profession, x.Credential.SubType) ?? NursysLicenseKind.Rn, x.Credential.ExpiryDate, x.Clinician.IsDemo);

        NursysEnrollmentRef Ref(DbEntity.NursysEnrollment x) => new(x.Id, x.Credential.Number ?? string.Empty, x.Credential.IssuingState ?? string.Empty,
            x.Clinician.LastName, x.Clinician.IsDemo, x.LastNotificationTimestamp);

        foreach (var row in rows)
        {
            try
            {
                if (row.Credential.DeletedAt is not null)
                {
                    if (row.Status == NursysEnrollmentStatusConstants.Enrolled)
                        await _nursys.Unenroll(Ref(row));
                    row.Status = NursysEnrollmentStatusConstants.Withdrawn;
                }
                else if (row.Status == NursysEnrollmentStatusConstants.Requested && (await _nursys.Enroll(Lookup(row))).Accepted)
                {
                    row.Status = NursysEnrollmentStatusConstants.Enrolled;
                    row.EnrolledTimestamp = now;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Nursys enrollment failed for credential {CredentialId}", row.CredentialId);
            }
        }

        await _context.SaveChangesAsync();

        var watched = rows.Where(x => x.Status == NursysEnrollmentStatusConstants.Enrolled).ToList();
        if (watched.Count == 0) return 0;

        var raised = 0;
        var since = watched.Max(x => x.LastNotificationTimestamp ?? x.EnrolledTimestamp ?? now.AddDays(-1));
        foreach (var notice in await _nursys.ReadNotifications(watched.Select(Ref).ToList(), since))
        {
            var row = watched.FirstOrDefault(x => x.Id == notice.EnrollmentId);
            if (row is null) continue;

            try
            {
                row.LastNotificationTimestamp = now;
                var name = $"{row.Clinician.FirstName} {row.Clinician.LastName}";
                var key = $"nursys:{row.Id}:{notice.Kind}:{notice.OccurredTimestamp:yyyyMMdd}";

                if (notice.Kind == NursysNotificationKind.Discipline)
                {
                    // A finding for a person, never an automatic rejection: the license goes to Flagged until someone looks.
                    await _verification.Persist(row.Credential, new LicenseCheckResult
                    {
                        Handled = true, Source = VerificationSourceConstants.Nursys, Status = VerificationStatusConstants.Discrepancy, Notes = notice.Summary,
                    }, raiseAlert: false);
                    if (await _alerts.Raise(row.ClinicianId, row.CredentialId, AlertTypeConstants.NursysDiscipline, $"{name}: {notice.Summary}", key)) raised++;
                }
                else
                {
                    await _verification.RunAutomaticAsSystem(row.CredentialId);
                    if (await _alerts.Raise(row.ClinicianId, row.CredentialId, AlertTypeConstants.LicenseStatusChanged, $"{name}: {notice.Summary}", key)) raised++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Nursys notice handling failed for enrollment {EnrollmentId}", notice.EnrollmentId);
            }
        }

        await _context.SaveChangesAsync();
        return raised;
    }

    public async Task<int> RunMessageDeliverySweep()
    {
        var now = _dateService.CurrentDate;

        if (_messaging.Enabled)
        {
            var due = await _context.Message
                .Where(x => x.Status == MessageStatusConstants.Queued && x.SendAfterTimestamp <= now)
                .OrderBy(x => x.SendAfterTimestamp)
                .Take(DeliveryBatchSize)
                .ToListAsync();

            foreach (var message in due)
            {
                try
                {
                    await _outbox.Deliver(message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Delivery sweep failed for message {MessageId}", message.Id);
                }
            }
        }

        // TODO(sim): replace with provider webhooks (SES/Postmark bounce + delivery, Twilio status callback) at POST webhook/email and POST webhook/sms.
        var sent = await _context.Message
            .Where(x => x.Status == MessageStatusConstants.Sent && x.ProviderMessageId != null && x.SentTimestamp != null)
            .OrderBy(x => x.SentTimestamp)
            .Take(DeliveryBatchSize * 5)
            .ToListAsync();

        foreach (var message in sent.Where(x => SimulatedDelivery.IsSimulated(x.ProviderMessageId)))
        {
            if (now - message.SentTimestamp!.Value < SimulatedDelivery.Delay(message.ProviderMessageId!)) continue;

            if (SimulatedDelivery.Undeliverable(message.Channel, message.ToAddress))
            {
                message.Status = message.Channel == MessageChannelConstants.Sms ? MessageStatusConstants.Failed : MessageStatusConstants.Bounced;
                message.Error = message.Channel == MessageChannelConstants.Sms ? "The carrier could not deliver the text." : "The address does not accept mail.";
            }
            else
            {
                message.Status = MessageStatusConstants.Delivered;
                message.DeliveredTimestamp = now;
            }
        }

        await _context.SaveChangesAsync();

        return await RaiseMessageFailures();
    }

    private async Task<int> RaiseMessageFailures()
    {
        var failed = await _context.Message
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Where(x => x.ClinicianId != null && (x.Status == MessageStatusConstants.Failed || x.Status == MessageStatusConstants.Bounced))
            .OrderByDescending(x => x.QueuedTimestamp)
            .Take(DeliveryBatchSize)
            .ToListAsync();

        var raised = 0;
        foreach (var message in failed)
        {
            // A sender that was never set up is a settings problem, shown on the message itself, not an alert per message.
            if (MessageOutbox.IsConfigurationFailure(message.Error)) continue;

            try
            {
                var who = message.Clinician is null ? string.Empty : $"{message.Clinician.FirstName} {message.Clinician.LastName}: ";
                var to = message.Channel == MessageChannelConstants.Sms ? PhoneNumber.Mask(message.ToAddress) : message.ToAddress;
                var what = message.Channel == MessageChannelConstants.Sms ? "Text" : "Email";
                var how = message.Status == MessageStatusConstants.Bounced ? "bounced" : "could not be delivered";

                if (await _alerts.Raise(message.ClinicianId!.Value, null, AlertTypeConstants.MessageFailed, $"{who}{what} to {to} {how}.", $"msg:{message.Id}"))
                    raised++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not raise a failed-message alert for {MessageId}", message.Id);
            }
        }

        return raised;
    }

    public async Task<int> RunChangeFeedSweep()
    {
        var clinicians = await _context.Clinician
            .AsNoTracking()
            .Where(x => x.DeletedAt == null && x.IsActive && x.Npi != null)
            .Select(x => new { x.Id, x.Npi, x.LastName, x.FirstName })
            .ToListAsync();
        if (clinicians.Count == 0) return 0;

        var byNpi = clinicians.GroupBy(x => x.Npi!).ToDictionary(g => g.Key, g => new Watched(g.First().Id, $"{g.First().FirstName} {g.First().LastName}"));

        // Not added to the context until a full read succeeds, so an NpiData outage leaves nothing behind.
        var cursor = await _context.NpiFeedCursor.FirstOrDefaultAsync(x => x.Name == FeedCursorName)
            ?? new DbEntity.NpiFeedCursor { Name = FeedCursorName, AfterSequence = 0 };

        var start = cursor.AfterSequence;
        var raised = 0;
        var finals = new List<long>();

        // NpiData watch lists are capped, so a large clinician set is read in batches from the same starting point.
        foreach (var batch in byNpi.Keys.Chunk(FeedNpiBatchSize))
        {
            var after = start;
            while (true)
            {
                var page = await _npiData.ReadChanges(batch, after, FeedPageSize);
                if (!page.Succeeded || page.Value is null)
                {
                    // Do not advance the cursor past anything we could not read; the next run retries from the same place.
                    _logger.LogWarning("NpiData change feed unavailable: {Error}", page.Error);
                    return raised;
                }

                foreach (var change in page.Value.Items)
                    raised += await Handle(change, byNpi);

                after = page.Value.NextAfterSequence;
                if (!page.Value.HasMore) break;
            }
            finals.Add(after);
        }

        // Batches share one cursor, so it moves to the slowest one; anything re-read is dropped by the dedupe key.
        cursor.AfterSequence = Math.Max(start, finals.Min());
        cursor.LastRunTimestamp = _dateService.CurrentDate;
        if (_context.Entry(cursor).State == EntityState.Detached) _context.NpiFeedCursor.Add(cursor);
        await _context.SaveChangesAsync();

        return raised;
    }

    private async Task<int> Handle(NpiChange change, Dictionary<string, Watched> byNpi)
    {
        if (!NpiChangeTypes.Watched.Contains(change.ChangeType) || !byNpi.TryGetValue(change.Npi, out var clinician))
            return 0;

        var clinicianId = clinician.Id;
        var name = clinician.Name;
        var raised = 0;

        try
        {
            // Re-run the checks the event can affect. Exclusion events and revocations re-check exclusion standing;
            // license events re-check each state license against the board data.
            var alreadyAlerted = false;
            if (change.ChangeType is NpiChangeTypes.ExclusionAdded or NpiChangeTypes.ExclusionRemoved or NpiChangeTypes.MedicareRevoked)
            {
                var run = await _exclusions.RunFor(clinicianId, checkedByUserId: null);
                // The check raises its own ExclusionHit alert when the lists confirm the listing.
                alreadyAlerted = change.ChangeType == NpiChangeTypes.ExclusionAdded && run.AnyListed;
            }

            if (change.ChangeType == NpiChangeTypes.LicenseStatusChanged)
                await RecheckLicenses(clinicianId);

            var type = change.ChangeType switch
            {
                NpiChangeTypes.ExclusionAdded => AlertTypeConstants.ExclusionHit,
                NpiChangeTypes.MedicareRevoked => AlertTypeConstants.MedicareRevoked,
                NpiChangeTypes.LicenseStatusChanged => AlertTypeConstants.LicenseStatusChanged,
                _ => AlertTypeConstants.Discrepancy,
            };

            // Removals only re-check; people care about new problems, not clearances.
            if (change.ChangeType == NpiChangeTypes.ExclusionRemoved || alreadyAlerted) return 0;

            var message = $"{name}: {change.ChangeType}" + (string.IsNullOrWhiteSpace(change.Summary) ? "." : $" ({change.Summary}).");
            if (await _alerts.Raise(clinicianId, null, type, message, $"npi:{change.Sequence}")) raised++;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change feed event {Sequence} for clinician {ClinicianId} failed", change.Sequence, clinicianId);
        }

        return raised;
    }

    private async Task RecheckLicenses(Guid clinicianId)
    {
        var ids = await _context.Credential
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.DeletedAt == null && x.Type == CredentialTypeConstants.StateLicense)
            .Select(x => x.Id)
            .ToListAsync();

        foreach (var id in ids)
            await _verification.RunAutomaticAsSystem(id);
    }
}
