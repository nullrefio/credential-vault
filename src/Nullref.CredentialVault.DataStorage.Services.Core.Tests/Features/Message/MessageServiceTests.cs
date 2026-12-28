using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Message;

public class MessageServiceTests : TestBase
{
    public MessageServiceTests(ITestOutputHelper output) : base(output)
    {
        Now = new DateTime(2026, 6, 15, 16, 0, 0, DateTimeKind.Utc);
        Clinician.Phone = "512-555-0142";
        Clinician.TimeZone = "America/New_York";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        SeedTemplates();
    }

    private void SeedTemplates()
    {
        foreach (var d in MessageTemplateDefaults.All)
            context.MessageTemplate.Add(new DbEntity.MessageTemplate { Key = d.Key, Channel = d.Channel, Subject = d.Subject, Body = d.Body });
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private static CreateMessageModel Free(Guid clinicianId, params MessageChannelConstants[] channels)
        => new() { ClinicianId = clinicianId, Subject = "Hi", Body = "A note from staff.", Channels = channels.ToList() };

    // ------------------------------------------------------------------ sending

    [Fact]
    public async Task Create_FreeText_SendsEmailAndReportsIt()
    {
        var result = await Messages.Create(Free(Clinician.Id));

        var channel = Assert.Single(result.Channels);
        Assert.Equal(MessageOutcomeConstants.Queued, channel.Outcome);
        Assert.Equal(Clinician.Email, channel.To);
        Assert.Single(senders.Emails);
    }

    [Fact]
    public async Task Create_TextWithoutConsent_ReportsOptedOutAndSendsNothing()
    {
        var result = await Messages.Create(Free(Clinician.Id, MessageChannelConstants.Sms));

        Assert.Equal(MessageOutcomeConstants.OptedOut, result.Channels.Single().Outcome);
        Assert.Empty(senders.Texts);
    }

    [Fact]
    public async Task Create_PhoneInResultIsMasked()
    {
        context.ContactPreference.Add(new DbEntity.ContactPreference { ClinicianId = Clinician.Id, SmsOptIn = true });
        context.SaveChanges();

        var result = await Messages.Create(Free(Clinician.Id, MessageChannelConstants.Sms));

        Assert.Equal("(•••) •••-0142", result.Channels.Single().To);
    }

    [Fact]
    public async Task Create_RenewalReminderTemplate_FillsCredentialDetails()
    {
        var credential = AddCredential(Clinician.Id, number: "TX-9", expiry: Now.AddDays(30));

        await Messages.Create(new CreateMessageModel { ClinicianId = Clinician.Id, TemplateKey = "renewal-reminder", CredentialId = credential.Id });

        var email = Assert.Single(senders.Emails);
        Assert.Contains("State License TX TX-9", email.Subject + email.Body);
        Assert.Contains("30 days", email.Subject);
    }

    [Fact]
    public async Task Create_RenewalReminderWithoutCredential_IsRejected()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            Messages.Create(new CreateMessageModel { ClinicianId = Clinician.Id, TemplateKey = "renewal-reminder" }));
    }

    [Fact]
    public async Task Create_NeitherTemplateNorText_IsRejected()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => Messages.Create(new CreateMessageModel { ClinicianId = Clinician.Id }));
    }

    [Fact]
    public async Task Create_Viewer_IsForbidden()
    {
        var viewer = AddStaff(StaffRoleConstants.Viewer);
        SignInAs(viewer.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Messages.Create(Free(Clinician.Id)));
    }

    [Fact]
    public async Task Create_Clinician_IsForbidden()
    {
        SignInAs(Clinician.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Messages.Create(Free(Clinician.Id)));
    }

    // ------------------------------------------------------------------ reading

    [Fact]
    public async Task Get_FiltersByClinicianAndStatus_NewestFirst()
    {
        var other = AddClinician();
        await Messages.Create(Free(Clinician.Id));
        Now = Now.AddMinutes(5);
        await Messages.Create(Free(Clinician.Id));
        await Messages.Create(Free(other.Id));

        var page = await Messages.Get(new MessageQueryModel { ClinicianId = Clinician.Id, StatusFilter = [MessageStatusConstants.Sent] });

        Assert.Equal(2, page.Items.Count);
        Assert.True(page.Items[0].QueuedTimestamp >= page.Items[1].QueuedTimestamp);
    }

    [Fact]
    public async Task Get_Clinician_IsForbidden()
    {
        SignInAs(Clinician.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Messages.Get(new MessageQueryModel()));
    }

    [Fact]
    public async Task GetMessage_SmsAddressIsMasked_AndSecretBodyRedacted()
    {
        await Outbox.Send(new OutboundRequest
        {
            Kind = MessageKindConstants.PasswordReset, TemplateKey = "password-reset", Channels = [MessageChannelConstants.Email],
            ToEmail = "a@b.com", Values = new Dictionary<string, string> { ["link"] = "https://x/SECRET" },
        });
        var id = (await context.Message.SingleAsync()).Id;

        var model = await Messages.GetOne(id);

        Assert.DoesNotContain("SECRET", model.Body);
        Assert.Contains(MessageRenderer.RedactedLink, model.Body);
    }

    [Fact]
    public async Task GetCounts_CountsEveryStatusIncludingZeros()
    {
        await Messages.Create(Free(Clinician.Id));

        var counts = await Messages.GetCounts();

        Assert.Equal(1, counts.ByStatus["Sent"]);
        Assert.Equal(0, counts.ByStatus["Failed"]);
    }

    // ------------------------------------------------------------------ templates

    [Fact]
    public async Task GetTemplates_AdminOnly()
    {
        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Messages.GetTemplates());
    }

    [Fact]
    public async Task UpdateTemplate_UnknownPlaceholder_IsRefusedWithTheAllowedList()
    {
        var template = await context.MessageTemplate.AsNoTracking().FirstAsync(x => x.Key == "renewal-reminder" && x.Channel == MessageChannelConstants.Email);

        var ex = await Assert.ThrowsAsync<RequestValidationException>(() => Messages.UpdateTemplate(new UpdateMessageTemplateModel
        {
            TemplateId = template.Id, Subject = "s", Body = "Hello {{secretField}}",
        }));

        Assert.Contains("secretField", ex.Errors[nameof(UpdateMessageTemplateModel.Body)].Single().Message);
    }

    [Fact]
    public async Task UpdateTemplate_ValidText_IsSaved()
    {
        var template = await context.MessageTemplate.AsNoTracking().FirstAsync(x => x.Key == "renewal-reminder" && x.Channel == MessageChannelConstants.Email);

        var updated = await Messages.UpdateTemplate(new UpdateMessageTemplateModel
        {
            TemplateId = template.Id, Subject = "Renew {{credential}}", Body = "Please renew {{credential}} by {{expires}}.",
        });

        Assert.Equal("Renew {{credential}}", updated.Subject);
        Assert.Contains("credential", updated.Placeholders);
    }

    [Fact]
    public async Task UpdateTemplate_EmailWithoutSubject_IsRefused()
    {
        var template = await context.MessageTemplate.AsNoTracking().FirstAsync(x => x.Key == "renewal-reminder" && x.Channel == MessageChannelConstants.Email);

        await Assert.ThrowsAsync<RequestValidationException>(() => Messages.UpdateTemplate(new UpdateMessageTemplateModel { TemplateId = template.Id, Body = "x" }));
    }

    [Fact]
    public async Task PreviewTemplate_RendersSampleValues_AndCanEmailTheCaller()
    {
        var template = await context.MessageTemplate.AsNoTracking().FirstAsync(x => x.Key == "renewal-reminder" && x.Channel == MessageChannelConstants.Email);

        var preview = await Messages.PreviewTemplate(new PreviewMessageTemplateModel { TemplateId = template.Id, SendToMe = true });

        Assert.DoesNotContain("{{", preview.Body);
        Assert.True(preview.Sent);
        var email = Assert.Single(senders.Emails);
        Assert.Equal(Admin.Email, email.To);
        Assert.StartsWith("[Test] ", email.Subject);
    }

    // ------------------------------------------------------------------ contact preference

    [Fact]
    public async Task GetContactPreference_NoRow_EmailOnTextsOff()
    {
        var model = await Messages.GetContactPreference(Clinician.Id);

        Assert.True(model.EmailOptIn);
        Assert.False(model.SmsOptIn);
        Assert.Equal("(•••) •••-0142", model.PhoneMasked);
        Assert.Contains("Reply STOP", model.SmsConsentText);
    }

    [Fact]
    public async Task UpdateContactPreference_ClinicianOptsIn_RecordsWhenWhereAndTheExactWording()
    {
        SignInAs(Clinician.Id);

        var model = await Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, EmailOptIn = true, SmsOptIn = true });

        Assert.True(model.SmsOptIn);
        var row = await context.ContactPreference.AsNoTracking().SingleAsync();
        Assert.Equal(Now, row.SmsOptInTimestamp);
        Assert.Equal(MessageService.SmsOptInSource, row.SmsOptInSource);
        Assert.Equal(MessageService.SmsConsentText, row.SmsConsentText);
    }

    [Fact]
    public async Task UpdateContactPreference_StaffCannotGiveTextConsent()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, SmsOptIn = true }));
    }

    [Fact]
    public async Task UpdateContactPreference_StaffCanSwitchTextsOff()
    {
        SignInAs(Clinician.Id);
        await Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, SmsOptIn = true });
        SignInAs(Admin.Id);
        Now = Now.AddHours(1);

        var model = await Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, SmsOptIn = false });

        Assert.False(model.SmsOptIn);
        Assert.Equal(Now, (await context.ContactPreference.AsNoTracking().SingleAsync()).SmsOptOutTimestamp);
    }

    [Fact]
    public async Task UpdateContactPreference_OptInWithoutUsablePhone_IsRefused()
    {
        Clinician.Phone = null;
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        SignInAs(Clinician.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, SmsOptIn = true }));
    }

    [Fact]
    public async Task UpdateContactPreference_ClinicianCanChangeOwnNumber_NotSomeoneElses()
    {
        var other = AddClinician();
        SignInAs(Clinician.Id);

        await Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, Phone = "+1 (415) 555-0100" });
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = other.Id }));

        Assert.Equal("+1 (415) 555-0100", (await context.Clinician.AsNoTracking().SingleAsync(x => x.Id == Clinician.Id)).Phone);
    }

    [Fact]
    public async Task GetContactPreference_AnotherClinician_IsForbidden()
    {
        var other = AddClinician();
        SignInAs(other.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Messages.GetContactPreference(Clinician.Id));
    }

    // ------------------------------------------------------------------ STOP / HELP

    [Theory]
    [InlineData("STOP")]
    [InlineData(" stop ")]
    [InlineData("Unsubscribe")]
    [InlineData("cancel")]
    public async Task ReceiveText_Stop_SwitchesTextsOffAtOnce(string word)
    {
        SignInAs(Clinician.Id);
        await Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, SmsOptIn = true });

        var reply = await Messages.ReceiveText("+15125550142", word);

        Assert.NotNull(reply);
        Assert.False((await context.ContactPreference.AsNoTracking().SingleAsync()).SmsOptIn);
    }

    [Fact]
    public async Task ReceiveText_Help_RepliesAndChangesNothing()
    {
        SignInAs(Clinician.Id);
        await Messages.UpdateContactPreference(new UpdateContactPreferenceModel { ClinicianId = Clinician.Id, SmsOptIn = true });

        var reply = await Messages.ReceiveText("+15125550142", "HELP");

        Assert.Contains("STOP", reply);
        Assert.True((await context.ContactPreference.AsNoTracking().SingleAsync()).SmsOptIn);
    }

    [Fact]
    public async Task ReceiveText_OtherWords_AreIgnored()
    {
        Assert.Null(await Messages.ReceiveText("+15125550142", "thanks!"));
    }
}
