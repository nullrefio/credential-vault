using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;
using Nullref.CredentialVault.Integrations.Messaging.Models;
using Nullref.CredentialVault.Integrations.Messaging.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Message;

public class MessageDeliverySweepTests : TestBase
{
    public MessageDeliverySweepTests(ITestOutputHelper output) : base(output)
    {
        Now = new DateTime(2026, 6, 15, 16, 0, 0, DateTimeKind.Utc);
        Clinician.TimeZone = "America/New_York";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private MonitoringSweeps Sweeps() => new(serviceConfiguration, Status, Alerts, Exclusions, Verification(), npiData, notifications, Outbox, messaging, Readiness, new Core.Features.Insight.Services.InsightService(serviceConfiguration), NursysGateway(), Screening(), Integrations(), Vms());

    private Task<IReadOnlyList<OutboundResult>> SendFree(string? email = null)
        => Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.Custom, TemplateKey = "custom", Channels = [MessageChannelConstants.Email],
            ClinicianId = Clinician.Id, CustomSubject = "Hi", CustomBody = "Hello",
        });

    [Fact]
    public async Task Sweep_SimulatedMessage_BecomesDeliveredAfterItsDelay()
    {
        senders.Answer = SendResult.Ok(SimulatedDelivery.NewProviderId());
        var id = (await SendFree()).Single().MessageId!.Value;
        var delay = SimulatedDelivery.Delay((await context.Message.AsNoTracking().SingleAsync(x => x.Id == id)).ProviderMessageId!);

        await Sweeps().RunMessageDeliverySweep();
        Assert.Equal(MessageStatusConstants.Sent, (await context.Message.AsNoTracking().SingleAsync(x => x.Id == id)).Status);

        Now = Now.Add(delay);
        await Sweeps().RunMessageDeliverySweep();

        var row = await context.Message.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(MessageStatusConstants.Delivered, row.Status);
        Assert.Equal(Now, row.DeliveredTimestamp);
    }

    [Fact]
    public async Task Sweep_BounceAddress_BouncesAndRaisesOneAlert()
    {
        Clinician.Email = "dana@bounce.example";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        senders.Answer = SendResult.Ok(SimulatedDelivery.NewProviderId());
        var id = (await SendFree()).Single().MessageId!.Value;
        Now = Now.AddMinutes(1);

        var first = await Sweeps().RunMessageDeliverySweep();
        var second = await Sweeps().RunMessageDeliverySweep();

        Assert.Equal(MessageStatusConstants.Bounced, (await context.Message.AsNoTracking().SingleAsync(x => x.Id == id)).Status);
        Assert.Equal(1, first);
        Assert.Equal(0, second);
        var alert = await context.Alert.AsNoTracking().SingleAsync();
        Assert.Equal(AlertTypeConstants.MessageFailed, alert.Type);
        Assert.Contains("bounced", alert.Message);
    }

    [Fact]
    public async Task Sweep_FailingNumber_FailsTheTextAndAlertsWithAMaskedNumber()
    {
        Clinician.Phone = "512-555-0000";
        context.Clinician.Update(Clinician);
        context.ContactPreference.Add(new DbEntity.ContactPreference { ClinicianId = Clinician.Id, SmsOptIn = true });
        context.SaveChanges();
        senders.Answer = SendResult.Ok(SimulatedDelivery.NewProviderId(), 1);
        await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.Custom, TemplateKey = "custom", Channels = [MessageChannelConstants.Sms],
            ClinicianId = Clinician.Id, CustomBody = "Hello",
        });
        Now = Now.AddMinutes(1);

        await Sweeps().RunMessageDeliverySweep();

        Assert.Equal(MessageStatusConstants.Failed, (await context.Message.AsNoTracking().SingleAsync()).Status);
        var alert = await context.Alert.AsNoTracking().SingleAsync();
        Assert.Contains("(•••) •••-0000", alert.Message);
        Assert.DoesNotContain("512", alert.Message);
    }

    [Fact]
    public async Task Sweep_QuietHoursMessage_IsSentOnceMorningArrives()
    {
        Now = new DateTime(2026, 6, 16, 2, 0, 0, DateTimeKind.Utc); // 22:00 local
        var id = (await SendFree()).Single().MessageId!.Value;
        await Sweeps().RunMessageDeliverySweep();
        Assert.Equal(MessageStatusConstants.Queued, (await context.Message.AsNoTracking().SingleAsync(x => x.Id == id)).Status);

        Now = new DateTime(2026, 6, 16, 13, 0, 0, DateTimeKind.Utc); // 09:00 local
        await Sweeps().RunMessageDeliverySweep();

        Assert.Equal(MessageStatusConstants.Sent, (await context.Message.AsNoTracking().SingleAsync(x => x.Id == id)).Status);
        Assert.Single(senders.Emails);
    }

    [Fact]
    public async Task Sweep_MessagingOff_SendsNothing()
    {
        Now = new DateTime(2026, 6, 16, 2, 0, 0, DateTimeKind.Utc);
        await SendFree();
        Now = new DateTime(2026, 6, 16, 14, 0, 0, DateTimeKind.Utc);
        messaging.Enabled = false;

        await Sweeps().RunMessageDeliverySweep();

        Assert.Empty(senders.Emails);
    }

    [Fact]
    public async Task Sweep_FailedBecauseSenderNotConfigured_RaisesNoAlert()
    {
        senders.Answer = SendResult.NotConfigured("Messaging:Smtp is not configured.");
        await SendFree();

        var raised = await Sweeps().RunMessageDeliverySweep();

        Assert.Equal(0, raised);
        Assert.Empty(context.Alert);
    }

    [Fact]
    public async Task Sweep_ReferenceEmailThatFails_HasNoClinicianSoNoAlert()
    {
        senders.Answer = SendResult.Rejected("mailbox full");
        await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.ReferenceRequest, TemplateKey = "reference-request", Channels = [MessageChannelConstants.Email],
            ToEmail = "ref@example.com", Values = new Dictionary<string, string> { ["link"] = "x" },
        });

        var raised = await Sweeps().RunMessageDeliverySweep();

        Assert.Equal(0, raised);
    }
}
