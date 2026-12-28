namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Message;

public class NotificationServiceTests : TestBase
{
    public NotificationServiceTests(ITestOutputHelper output) : base(output)
    {
        Now = new DateTime(2026, 6, 15, 16, 0, 0, DateTimeKind.Utc);
        Clinician.TimeZone = "America/New_York";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task SendPasswordReset_LinkIsInTheEmail_NotInTheDatabase()
    {
        await Notifications.SendPasswordReset("dana@example.com", "Dana", "RAWTOKEN", Now.AddHours(1));

        var email = Assert.Single(senders.Emails);
        Assert.Contains("https://cv.test/reset-password?token=RAWTOKEN&email=dana%40example.com", email.Body);
        Assert.Contains("60 minutes", email.Body);
        Assert.DoesNotContain("RAWTOKEN", (await context.Message.SingleAsync()).Body);
    }

    [Fact]
    public async Task SendReferenceRequest_LinkUsesTheRefereePath()
    {
        var requestId = Guid.NewGuid();
        await Notifications.SendReferenceRequest(requestId, "ref@example.com", "Sam", "Dana Reyes", "TOK", Now.AddDays(14));
        var stored = await context.Message.SingleAsync();
        Assert.Equal((nameof(DbEntity.ReferenceRequest), requestId), (stored.RelatedEntityType, stored.RelatedEntityId));

        var email = Assert.Single(senders.Emails);
        Assert.Contains("https://cv.test/r/TOK", email.Body);
        Assert.Contains("Dana Reyes", email.Subject);
    }

    [Fact]
    public async Task SendAlert_GoesToActiveAdminsAndCredentialers_NotRecruitersViewersOrInactive()
    {
        AddStaff(StaffRoleConstants.Credentialer);
        AddStaff(StaffRoleConstants.Recruiter);
        AddStaff(StaffRoleConstants.Viewer);
        AddStaff(StaffRoleConstants.Admin, isActive: false);

        await Notifications.SendAlert(AlertTypeConstants.ExclusionHit, "Dana is on a list.");

        Assert.Equal(2, senders.Emails.Count);
        Assert.All(senders.Emails, e => Assert.Contains("Dana is on a list.", e.Body));
        Assert.All(senders.Emails, e => Assert.Contains("Exclusion Hit", e.Subject));
    }

    [Fact]
    public async Task SendAlert_MessageFailed_SendsNothing()
    {
        await Notifications.SendAlert(AlertTypeConstants.MessageFailed, "An email bounced.");

        Assert.Empty(senders.Emails);
    }

    [Fact]
    public async Task SendRenewalReminder_ReminderAgainInSameWindow_IsIgnored()
    {
        var credential = AddCredential(Clinician.Id, expiry: Now.AddDays(10));

        await Notifications.SendRenewalReminder(Clinician.Id, credential.Id, "rem:1");
        var second = await Notifications.SendRenewalReminder(Clinician.Id, credential.Id, "rem:1");

        Assert.Equal(MessageOutcomeConstants.Duplicate, second.Single(x => x.Channel == MessageChannelConstants.Email).Outcome);
        Assert.Single(senders.Emails);
    }

    [Fact]
    public async Task SendRenewalReminder_CredentialWithoutExpiry_SendsNothing()
    {
        var credential = AddCredential(Clinician.Id, expiry: null);

        var results = await Notifications.SendRenewalReminder(Clinician.Id, credential.Id, "x");

        Assert.Empty(results);
        Assert.Empty(senders.Emails);
    }

    [Fact]
    public async Task SendPacketLink_LinkUsesThePacketPath()
    {
        await Notifications.SendPacketLink("vms@hospital.org", "Dana Reyes", "Staff 1", "PTOK", Now.AddDays(7));

        Assert.Contains("https://cv.test/p/PTOK", Assert.Single(senders.Emails).Body);
    }

    [Fact]
    public async Task EveryRequestKind_RendersWithNoLeftoverBraces()
    {
        context.ContactPreference.Add(new DbEntity.ContactPreference { ClinicianId = Clinician.Id, SmsOptIn = true });
        Clinician.Phone = "512-555-0142";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        messaging.ClinicianDailySmsCap = 20;

        await Notifications.SendMissingItemsRequest(Clinician.Id, Guid.NewGuid(), "Riverside", Now.AddDays(10), ["TB test", "ACLS"]);
        await Notifications.SendChecklistRequest(Clinician.Id, Guid.NewGuid(), "ICU RN");
        await Notifications.SendAttestationRequest(Clinician.Id, Guid.NewGuid(), "HIPAA");
        await Notifications.SendScreeningInvite(Clinician.Id, Guid.NewGuid(), "background check", "https://vendor.example/start");

        Assert.Equal(4, senders.Emails.Count);
        Assert.Equal(4, senders.Texts.Count);
        Assert.All(senders.Emails, e => Assert.DoesNotContain("{{", e.Subject + e.Body));
        Assert.All(senders.Texts, t => Assert.DoesNotContain("{{", t.Body));
    }
}
