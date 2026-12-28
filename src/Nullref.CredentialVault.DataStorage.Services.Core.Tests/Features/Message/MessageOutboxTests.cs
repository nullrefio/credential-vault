using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;
using Nullref.CredentialVault.Integrations.Messaging.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Message;

public class MessageOutboxTests : TestBase
{
    public MessageOutboxTests(ITestOutputHelper output) : base(output)
    {
        Clinician.Phone = "(512) 555-0142";
        Clinician.TimeZone = "America/New_York";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        Now = new DateTime(2026, 6, 15, 16, 0, 0, DateTimeKind.Utc); // noon in New York
    }

    private OutboundRequest Reminder(string? dedupe = "k1", params MessageChannelConstants[] channels) => new()
    {
        Kind = MessageKindConstants.RenewalReminder,
        TemplateKey = MessageTemplateDefaults.RenewalReminder,
        Channels = channels.Length == 0 ? [MessageChannelConstants.Email, MessageChannelConstants.Sms] : channels,
        ClinicianId = Clinician.Id,
        DedupeKey = dedupe,
        Values = new Dictionary<string, string> { ["credential"] = "RN license", ["expires"] = "Jul 15, 2026", ["days"] = "30", ["link"] = "https://cv.test/me" },
    };

    private void OptInToTexts()
    {
        context.ContactPreference.Add(new DbEntity.ContactPreference { ClinicianId = Clinician.Id, SmsOptIn = true, SmsOptInTimestamp = Now });
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Send_NoTextOptIn_EmailGoesAndTextIsSkipped()
    {
        var results = await Outbox.Send(Reminder());

        Assert.Equal(MessageOutcomeConstants.Queued, results.Single(x => x.Channel == MessageChannelConstants.Email).Outcome);
        Assert.Equal(MessageOutcomeConstants.OptedOut, results.Single(x => x.Channel == MessageChannelConstants.Sms).Outcome);
        Assert.Single(senders.Emails);
        Assert.Empty(senders.Texts);
    }

    [Fact]
    public async Task Send_OptedInToTexts_TextCarriesSenderAndStopLine()
    {
        OptInToTexts();

        await Outbox.Send(Reminder());

        var text = Assert.Single(senders.Texts);
        Assert.Equal("+15125550142", text.To);
        Assert.StartsWith("Credential Vault: ", text.Body);
        Assert.Contains("Reply STOP to opt out, HELP for help.", text.Body);
        var row = await context.Message.SingleAsync(x => x.Channel == MessageChannelConstants.Sms);
        Assert.Equal(MessageStatusConstants.Sent, row.Status);
        Assert.Equal(1, row.Segments);
    }

    [Fact]
    public async Task Send_EmailOptedOut_NothingGoes()
    {
        context.ContactPreference.Add(new DbEntity.ContactPreference { ClinicianId = Clinician.Id, EmailOptIn = false });
        context.SaveChanges();

        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        Assert.Equal(MessageOutcomeConstants.OptedOut, results.Single().Outcome);
        Assert.Empty(senders.Emails);
        Assert.Empty(context.Message);
    }

    [Fact]
    public async Task Send_ReminderEmail_CarriesPostalAddressAndPreferencesLink()
    {
        await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        var email = Assert.Single(senders.Emails);
        Assert.Contains(messaging.PostalAddress, email.Body);
        Assert.Contains("https://cv.test/me/settings", email.Body);
    }

    [Fact]
    public async Task Send_SameDedupeKeyTwice_QueuesOnce()
    {
        await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));
        var again = await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        Assert.Equal(MessageOutcomeConstants.Duplicate, again.Single().Outcome);
        Assert.Equal(1, await context.Message.CountAsync());
    }

    [Fact]
    public async Task Send_OutsideLocalHours_WaitsForMorning_AndIsNotSentYet()
    {
        Now = new DateTime(2026, 6, 16, 2, 0, 0, DateTimeKind.Utc); // 22:00 in New York

        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        var row = await context.Message.SingleAsync(x => x.Id == results.Single().MessageId);
        Assert.Equal(MessageStatusConstants.Queued, row.Status);
        Assert.Equal(new DateTime(2026, 6, 16, 13, 0, 0, DateTimeKind.Utc), row.SendAfterTimestamp);
        Assert.Empty(senders.Emails);
    }

    [Fact]
    public async Task Send_ZoneFromLicenseState_WhenClinicianHasNoZone()
    {
        Clinician.TimeZone = null;
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        AddCredential(Clinician.Id, state: "CA");
        Now = new DateTime(2026, 6, 15, 14, 0, 0, DateTimeKind.Utc); // 07:00 in California, 10:00 in New York

        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        var row = await context.Message.SingleAsync(x => x.Id == results.Single().MessageId);
        Assert.Equal(new DateTime(2026, 6, 15, 16, 0, 0, DateTimeKind.Utc), row.SendAfterTimestamp); // 09:00 Pacific
    }

    [Fact]
    public async Task Send_ClinicianDailyTextCap_StopsTheThird()
    {
        OptInToTexts();
        messaging.ClinicianDailySmsCap = 2;

        var outcomes = new List<MessageOutcomeConstants>();
        foreach (var n in Enumerable.Range(1, 3))
            outcomes.Add((await Outbox.Send(Reminder($"k{n}", MessageChannelConstants.Sms))).Single().Outcome);

        Assert.Equal([MessageOutcomeConstants.Queued, MessageOutcomeConstants.Queued, MessageOutcomeConstants.LimitReached], outcomes);
    }

    [Fact]
    public async Task Send_AgencyDailyTextCap_StopsTheNext()
    {
        OptInToTexts();
        messaging.DailySmsCap = 1;

        await Outbox.Send(Reminder("a", MessageChannelConstants.Sms));
        var second = await Outbox.Send(Reminder("b", MessageChannelConstants.Sms));

        Assert.Equal(MessageOutcomeConstants.LimitReached, second.Single().Outcome);
    }

    [Fact]
    public async Task Send_TextsSwitchedOff_NoTextEvenWithOptIn()
    {
        OptInToTexts();
        messaging.SmsEnabled = false;

        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Sms));

        Assert.Equal(MessageOutcomeConstants.ChannelOff, results.Single().Outcome);
    }

    [Fact]
    public async Task Send_MessagingOff_WritesRowButSendsNothing()
    {
        messaging.Enabled = false;

        await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        Assert.Empty(senders.Emails);
        Assert.Equal(MessageStatusConstants.Queued, (await context.Message.SingleAsync()).Status);
    }

    [Fact]
    public async Task Send_ClinicianWithoutUsablePhone_NoAddress()
    {
        OptInToTexts();
        Clinician.Phone = "12345";
        context.Clinician.Update(Clinician);
        context.SaveChanges();

        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Sms));

        Assert.Equal(MessageOutcomeConstants.NoAddress, results.Single().Outcome);
    }

    [Fact]
    public async Task Send_PasswordReset_SentAtOnceWithRealLink_StoredWithoutIt()
    {
        var results = await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.PasswordReset,
            TemplateKey = MessageTemplateDefaults.PasswordReset,
            Channels = [MessageChannelConstants.Email],
            ToEmail = "dana@example.com",
            Values = new Dictionary<string, string> { ["name"] = "Dana", ["minutes"] = "60", ["link"] = "https://cv.test/reset-password?token=SECRET123" },
        });

        Assert.Equal(MessageOutcomeConstants.Queued, results.Single().Outcome);
        Assert.Contains("SECRET123", Assert.Single(senders.Emails).Body);
        var row = await context.Message.SingleAsync();
        Assert.DoesNotContain("SECRET123", row.Body);
        Assert.Contains(MessageRenderer.RedactedLink, row.Body);
        Assert.Equal(MessageStatusConstants.Sent, row.Status);
        Assert.DoesNotContain(messaging.PostalAddress, row.Body); // transactional mail has no marketing footer
    }

    [Fact]
    public async Task Send_PasswordReset_IgnoresOptOutAndQuietHours()
    {
        context.ContactPreference.Add(new DbEntity.ContactPreference { ClinicianId = Clinician.Id, EmailOptIn = false });
        context.SaveChanges();
        Now = new DateTime(2026, 6, 16, 5, 0, 0, DateTimeKind.Utc);

        await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.PasswordReset,
            TemplateKey = MessageTemplateDefaults.PasswordReset,
            Channels = [MessageChannelConstants.Email],
            ToEmail = Clinician.Email,
            Values = new Dictionary<string, string> { ["link"] = "x" },
        });

        Assert.Single(senders.Emails);
    }

    [Fact]
    public async Task Deliver_SecretMessageRejected_FailsAtOnce_NoRetryPossible()
    {
        senders.Answer = SendResult.Rejected("mailbox full");

        await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.ReferenceRequest,
            TemplateKey = MessageTemplateDefaults.ReferenceRequest,
            Channels = [MessageChannelConstants.Email],
            ToEmail = "ref@example.com",
            Values = new Dictionary<string, string> { ["link"] = "https://cv.test/r/T" },
        });

        var row = await context.Message.SingleAsync();
        Assert.Equal(MessageStatusConstants.Failed, row.Status);
        Assert.Equal("mailbox full", row.Error);
    }

    [Fact]
    public async Task Deliver_OrdinaryMessageRejected_RetriesWithBackoffThenFails()
    {
        senders.Answer = SendResult.Rejected("try later");
        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));
        var id = results.Single().MessageId!.Value;

        var row = await context.Message.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(MessageStatusConstants.Queued, row.Status);
        Assert.Equal(1, row.AttemptCount);
        Assert.Equal(Now.AddMinutes(2), row.SendAfterTimestamp);

        for (var attempt = 2; attempt <= MessageOutbox.MaxAttempts; attempt++)
        {
            var queued = await context.Message.SingleAsync(x => x.Id == id);
            await Outbox.Deliver(queued);
        }

        Assert.Equal(MessageStatusConstants.Failed, (await context.Message.AsNoTracking().SingleAsync(x => x.Id == id)).Status);
    }

    [Fact]
    public async Task Deliver_NotConfigured_FailsWithTheReason()
    {
        senders.Answer = SendResult.NotConfigured("Messaging:Smtp is not configured.");

        await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        var row = await context.Message.SingleAsync();
        Assert.Equal(MessageStatusConstants.Failed, row.Status);
        Assert.Equal("Messaging:Smtp is not configured.", row.Error);
    }

    [Fact]
    public async Task Deliver_StopArrivedAfterQueueing_MarksOptedOutAndSendsNothing()
    {
        OptInToTexts();
        messaging.Enabled = false;
        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Sms));
        var pref = await context.ContactPreference.SingleAsync();
        pref.SmsOptIn = false;
        await context.SaveChangesAsync();
        messaging.Enabled = true;

        await Outbox.Deliver(await context.Message.SingleAsync(x => x.Id == results.Single().MessageId));

        Assert.Equal(MessageStatusConstants.OptedOut, (await context.Message.AsNoTracking().SingleAsync()).Status);
        Assert.Empty(senders.Texts);
    }

    [Fact]
    public async Task Send_CustomText_BracesTypedByAPersonSurvive()
    {
        await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.Custom,
            TemplateKey = MessageTemplateDefaults.Custom,
            Channels = [MessageChannelConstants.Email],
            ClinicianId = Clinician.Id,
            CustomSubject = "Hello",
            CustomBody = "Use {{this}} literally",
        });

        Assert.Contains("Use {{this}} literally", Assert.Single(senders.Emails).Body);
    }

    [Fact]
    public async Task Send_EditedTemplateInDatabase_IsUsedInsteadOfTheDefault()
    {
        context.MessageTemplate.Add(new DbEntity.MessageTemplate
        {
            Key = MessageTemplateDefaults.RenewalReminder,
            Channel = MessageChannelConstants.Email,
            Subject = "Custom subject {{days}}",
            Body = "Custom body for {{credential}}",
        });
        context.SaveChanges();

        await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        var email = Assert.Single(senders.Emails);
        Assert.Equal("Custom subject 30", email.Subject);
        Assert.StartsWith("Custom body for RN license", email.Body);
    }

    [Fact]
    public async Task Send_InactiveTemplate_NothingGoes()
    {
        context.MessageTemplate.Add(new DbEntity.MessageTemplate
        {
            Key = MessageTemplateDefaults.RenewalReminder, Channel = MessageChannelConstants.Email, Subject = "s", Body = "b", IsActive = false,
        });
        context.SaveChanges();

        var results = await Outbox.Send(Reminder(channels: MessageChannelConstants.Email));

        Assert.Equal(MessageOutcomeConstants.NoTemplate, results.Single().Outcome);
    }
}
