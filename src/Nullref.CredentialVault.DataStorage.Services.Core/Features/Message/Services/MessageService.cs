using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;

public interface IMessageService
{
    [QueryMethod]
    Task<PaginatedResponseModel<MessageModel>> Get(MessageQueryModel query);

    [QueryMethod("Counts")]
    Task<MessageCountsModel> GetCounts();

    [QueryMethod("Find")]
    Task<MessageModel> GetOne(Guid messageId);

    /// <summary>Staff send a one-off to a clinician from a template or in their own words.</summary>
    [CommandMethod]
    Task<MessageSendResultModel> Create(CreateMessageModel model);

    [QueryMethod("Templates")]
    Task<ListItemsModel<MessageTemplateModel>> GetTemplates();

    [CommandMethod("UpdateTemplate")]
    Task<MessageTemplateModel> UpdateTemplate(UpdateMessageTemplateModel model);

    [CommandMethod("PreviewTemplate")]
    Task<MessagePreviewModel> PreviewTemplate(PreviewMessageTemplateModel model);

    [QueryMethod("ContactPreference")]
    Task<ContactPreferenceModel> GetContactPreference(Guid clinicianId);

    [CommandMethod("UpdateContactPreference")]
    Task<ContactPreferenceModel> UpdateContactPreference(UpdateContactPreferenceModel model);
}

/// <summary>
/// The outbox as staff and clinicians use it. Reading and sending are for staff with the message permissions; a clinician
/// reads and changes only their own contact preference. Sending goes through <see cref="IMessageOutbox"/> so consent, quiet
/// hours and caps are the same for a person clicking Send as for the monitoring sweeps.
/// </summary>
[ScopedLifetime]
public class MessageService : ServiceBase, IMessageService
{
    /// <summary>What the clinician agrees to when they turn texts on. Stored verbatim with the opt-in.</summary>
    public const string SmsConsentText =
        "I agree to receive text messages from Credential Vault about my credentials, such as expiry reminders and requests for documents. "
        + "Up to 2 messages a day. Message and data rates may apply. Reply STOP to opt out or HELP for help. "
        + "Agreeing is not required to use Credential Vault.";

    public const string SmsOptInSource = "Clinician settings";

    private readonly IMessageOutbox _outbox;
    private readonly MessagingSettings _settings;

    public MessageService(IServiceConfiguration serviceConfiguration, IMessageOutbox outbox, MessagingSettings settings)
        : base(serviceConfiguration)
    {
        _outbox = outbox.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
    }

    // ----------------------------------------------------------------------------------------- the outbox

    public async Task<PaginatedResponseModel<MessageModel>> Get(MessageQueryModel query)
    {
        query.Validate();
        await GetCallerStaff();

        var statuses = query.StatusFilter is { Count: > 0 } ? query.StatusFilter : null;

        var lambda = _context.Message
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Where(x => query.ClinicianId == null || x.ClinicianId == query.ClinicianId)
            .Where(x => query.Channel == null || x.Channel == query.Channel)
            .Where(x => query.Kind == null || x.Kind == query.Kind)
            .Where(x => statuses == null || statuses.Contains(x.Status))
            .Where(x => query.RelatedEntityType == null || x.RelatedEntityType == query.RelatedEntityType)
            .Where(x => query.RelatedEntityId == null || x.RelatedEntityId == query.RelatedEntityId)
            .WhereContainsCi(query.Search?.Trim(), x => x.Subject, x => x.ToAddress, x => x.Clinician!.LastName, x => x.Clinician!.FirstName);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        if (string.IsNullOrWhiteSpace(query.Order))
            query.Order = nameof(MessageModel.QueuedTimestamp) + ",desc";

        return await lambda
            .Mapper(query, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(cacher);
    }

    public async Task<MessageCountsModel> GetCounts()
    {
        await GetCallerStaff();

        var rows = await _context.Message.AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return new MessageCountsModel
        {
            ByStatus = Enum.GetValues<MessageStatusConstants>()
                .Where(x => x != MessageStatusConstants.Unknown)
                .ToDictionary(x => x.ToString(), x => rows.FirstOrDefault(r => r.Status == x)?.Count ?? 0),
        };
    }

    public async Task<MessageModel> GetOne(Guid messageId)
    {
        await GetCallerStaff();

        var message = await _context.Message
            .AsNoTracking()
            .Include(x => x.Clinician)
            .FirstOrDefaultAsync(x => x.Id == messageId)
            .ThrowIfNotFoundAsync(nameof(_context.Message));

        return message.ToModel();
    }

    public async Task<MessageSendResultModel> Create(CreateMessageModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        var clinician = await _context.Clinician.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var channels = model.Channels is { Count: > 0 } ? model.Channels : [MessageChannelConstants.Email];
        var request = string.IsNullOrWhiteSpace(model.TemplateKey)
            ? new OutboundRequest
            {
                Kind = MessageKindConstants.Custom,
                TemplateKey = MessageTemplateDefaults.Custom,
                Channels = channels,
                ClinicianId = clinician.Id,
                CustomSubject = model.Subject?.Trim(),
                CustomBody = model.Body!.Trim(),
            }
            : await TemplatedRequest(model, clinician, channels);

        var results = await _outbox.Send(request);

        return new MessageSendResultModel
        {
            Channels = results.Select(x => new MessageSendChannelModel
            {
                Channel = x.Channel,
                Outcome = x.Outcome,
                MessageId = x.MessageId,
                To = x.To,
                Reason = x.Reason,
            }).ToList(),
        };
    }

    private async Task<OutboundRequest> TemplatedRequest(CreateMessageModel model, DbEntity.Clinician clinician, IReadOnlyList<MessageChannelConstants> channels)
    {
        var key = model.TemplateKey!.Trim().ToLowerInvariant();
        if (MessageTemplateDefaults.Allowed(key) is null)
            throw ValidationFailure.For(nameof(model.TemplateKey), "That template does not exist.");

        var values = new Dictionary<string, string> { ["link"] = $"{_settings.PublicUrl.TrimEnd('/')}/me" };
        var kind = KindFor(key);

        if (key == MessageTemplateDefaults.RenewalReminder)
        {
            if (model.CredentialId is not { } credentialId)
                throw ValidationFailure.For(nameof(model.CredentialId), "Pick the credential to remind about.");

            var credential = await _context.Credential.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == credentialId && x.ClinicianId == clinician.Id && x.DeletedAt == null)
                .ThrowIfNotFoundAsync(nameof(_context.Credential));

            if (credential.ExpiryDate is not { } expiry)
                throw ValidationFailure.For(nameof(model.CredentialId), "That credential has no expiry date to remind about.");

            values["credential"] = NotificationValues.CredentialName(credential);
            values["expires"] = expiry.ToString("MMM d, yyyy");
            values["days"] = Math.Max(0, (expiry.Date - _dateService.CurrentDate.Date).Days).ToString();

            return new OutboundRequest
            {
                Kind = kind, TemplateKey = key, Channels = channels, ClinicianId = clinician.Id, Values = values,
                RelatedEntityType = nameof(DbEntity.Credential), RelatedEntityId = credential.Id,
            };
        }

        // The other templates need a record that does not exist yet (assignments, checklists); until then staff write their own.
        throw ValidationFailure.For(nameof(model.TemplateKey), "That template is sent from its own screen. Write the message yourself, or choose the renewal reminder.");
    }

    internal static MessageKindConstants KindFor(string templateKey) => templateKey switch
    {
        MessageTemplateDefaults.PasswordReset => MessageKindConstants.PasswordReset,
        MessageTemplateDefaults.ReferenceRequest => MessageKindConstants.ReferenceRequest,
        MessageTemplateDefaults.StaffAlert => MessageKindConstants.StaffAlert,
        MessageTemplateDefaults.RenewalReminder => MessageKindConstants.RenewalReminder,
        MessageTemplateDefaults.MissingItems => MessageKindConstants.MissingItemsRequest,
        MessageTemplateDefaults.ChecklistRequest => MessageKindConstants.ChecklistRequest,
        MessageTemplateDefaults.AttestationRequest => MessageKindConstants.AttestationRequest,
        MessageTemplateDefaults.ScreeningInvite => MessageKindConstants.ScreeningInvite,
        MessageTemplateDefaults.PacketLink => MessageKindConstants.PacketLink,
        _ => MessageKindConstants.Custom,
    };

    // ----------------------------------------------------------------------------------------- templates

    public async Task<ListItemsModel<MessageTemplateModel>> GetTemplates()
    {
        await GetCallerStaff(StaffRoleConstants.Admin);

        return await _context.MessageTemplate
            .AsNoTracking()
            .OrderBy(x => x.Key).ThenBy(x => x.Channel)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }

    public async Task<MessageTemplateModel> UpdateTemplate(UpdateMessageTemplateModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin);

        var template = await _context.MessageTemplate
            .FirstOrDefaultAsync(x => x.Id == model.TemplateId)
            .ThrowIfNotFoundAsync(nameof(_context.MessageTemplate));

        ValidateText(template, model.Subject, model.Body, nameof(model.Body));

        template.Subject = template.Channel == MessageChannelConstants.Email ? model.Subject?.Trim() : null;
        template.Body = model.Body.Trim();
        template.IsActive = model.IsActive;
        await _context.SaveChangesAsync();

        return template.ToModel();
    }

    public async Task<MessagePreviewModel> PreviewTemplate(PreviewMessageTemplateModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(StaffRoleConstants.Admin);

        var template = await _context.MessageTemplate.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == model.TemplateId)
            .ThrowIfNotFoundAsync(nameof(_context.MessageTemplate));

        var subject = model.Subject ?? template.Subject;
        var body = model.Body ?? template.Body;
        ValidateText(template, subject, body, nameof(model.Body));

        var values = SampleValues(caller.DisplayName);
        var renderedBody = MessageRenderer.Render(body, values);
        var renderedSubject = template.Channel == MessageChannelConstants.Email && subject is not null ? MessageRenderer.Render(subject, values) : null;
        if (template.Channel == MessageChannelConstants.Sms) renderedBody = MessageRenderer.ForSms(renderedBody, ConfigHelper.SiteName);

        var sent = false;
        if (model.SendToMe && template.Channel == MessageChannelConstants.Email)
        {
            var results = await _outbox.Send(new OutboundRequest
            {
                Kind = MessageKindConstants.Custom,
                TemplateKey = MessageTemplateDefaults.Custom,
                Channels = [MessageChannelConstants.Email],
                StaffUserId = caller.Id,
                CustomSubject = $"[Test] {renderedSubject}",
                CustomBody = renderedBody,
            });
            sent = results.Any(x => x.Outcome == MessageOutcomeConstants.Queued);
        }

        return new MessagePreviewModel { Subject = renderedSubject, Body = renderedBody, Sent = sent };
    }

    private static void ValidateText(DbEntity.MessageTemplate template, string? subject, string body, string field)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw ValidationFailure.For(field, "The message cannot be empty.");

        if (template.Channel == MessageChannelConstants.Email && string.IsNullOrWhiteSpace(subject))
            throw ValidationFailure.For(nameof(UpdateMessageTemplateModel.Subject), "An email needs a subject.");

        var allowed = MessageTemplateDefaults.Allowed(template.Key) ?? MessageTemplateDefaults.Common;
        var unknown = MessageRenderer.PlaceholdersIn(body)
            .Concat(subject is null ? [] : MessageRenderer.PlaceholdersIn(subject))
            .FirstOrDefault(p => !allowed.Contains(p, StringComparer.OrdinalIgnoreCase));
        if (unknown is not null)
            throw ValidationFailure.For(field, $"{{{{{unknown}}}}} is not available in this template. You can use: {string.Join(", ", allowed.Select(x => "{{" + x + "}}"))}.");
    }

    private Dictionary<string, string> SampleValues(string staffName) => new(StringComparer.OrdinalIgnoreCase)
    {
        ["siteName"] = ConfigHelper.SiteName,
        ["signOff"] = MessageTemplateDefaults.SignOffText,
        ["name"] = staffName,
        ["firstName"] = "Dana",
        ["clinicianName"] = "Dana Reyes",
        ["credential"] = "Texas RN license TX-123456",
        ["expires"] = _dateService.CurrentDate.AddDays(30).ToString("MMM d, yyyy"),
        ["days"] = "30",
        ["link"] = $"{_settings.PublicUrl.TrimEnd('/')}/me",
        ["minutes"] = "60",
        ["alertType"] = "Expiring in 30 days",
        ["message"] = "Dana Reyes: RN license expires soon.",
        ["facility"] = "Riverside Medical Center",
        ["startDate"] = _dateService.CurrentDate.AddDays(14).ToString("MMM d, yyyy"),
        ["items"] = "- TB test\n- ACLS card",
        ["count"] = "2",
        ["checklist"] = "ICU RN",
        ["attestation"] = "HIPAA privacy and security",
        ["screening"] = "background check",
        ["senderName"] = staffName,
    };

    // ----------------------------------------------------------------------------------------- contact preference

    public async Task<ContactPreferenceModel> GetContactPreference(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);

        var clinician = await _context.Clinician.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == clinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var preference = await _context.ContactPreference.AsNoTracking().FirstOrDefaultAsync(x => x.ClinicianId == clinicianId);

        return clinician.ToModel(preference);
    }

    public async Task<ContactPreferenceModel> UpdateContactPreference(UpdateContactPreferenceModel model)
    {
        model.Validate();
        await EnsureStaffOrSelf(model.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);
        var self = IsCallerClinician(model.ClinicianId);

        var clinician = await _context.Clinician
            .FirstOrDefaultAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var preference = await _context.ContactPreference.FirstOrDefaultAsync(x => x.ClinicianId == model.ClinicianId);
        var now = _dateService.CurrentDate;

        if (preference is null)
        {
            preference = new DbEntity.ContactPreference { ClinicianId = model.ClinicianId };
            _context.ContactPreference.Add(preference);
        }

        // Only the clinician can give consent to texts or change the number it goes to; staff can only switch things off.
        if (model.SmsOptIn && !preference.SmsOptIn && !self)
            throw ValidationFailure.For(nameof(model.SmsOptIn), "Only the clinician can agree to texts.");

        if (self && !string.IsNullOrWhiteSpace(model.Phone))
            clinician.Phone = model.Phone.Trim();

        if (model.SmsOptIn && PhoneNumber.ToE164(clinician.Phone) is null)
            throw ValidationFailure.For(nameof(model.Phone), "Add a mobile number to get texts.");

        if (model.SmsOptIn && !preference.SmsOptIn)
        {
            preference.SmsOptIn = true;
            preference.SmsOptInTimestamp = now;
            preference.SmsOptInSource = SmsOptInSource;
            preference.SmsConsentText = SmsConsentText;
            preference.SmsOptOutTimestamp = null;
        }
        else if (!model.SmsOptIn && preference.SmsOptIn)
        {
            preference.SmsOptIn = false;
            preference.SmsOptOutTimestamp = now;
        }

        if (model.EmailOptIn != preference.EmailOptIn)
        {
            preference.EmailOptIn = model.EmailOptIn;
            preference.EmailOptOutTimestamp = model.EmailOptIn ? null : now;
        }

        await _context.SaveChangesAsync();
        return clinician.ToModel(preference);
    }

    /// <summary>
    /// Applies a text a clinician sent back. STOP, UNSUBSCRIBE and CANCEL switch texts off at once; HELP changes nothing and
    /// gets a fixed reply. Returns the reply to send, or null for any other text. Called by the provider's inbound webhook.
    /// </summary>
    /// <remarks>TODO(sim): the Twilio inbound webhook (POST webhook/sms) is not built; MockData and tests call this directly.</remarks>
    public async Task<string?> ReceiveText(string from, string body)
    {
        var word = body.Trim().ToUpperInvariant();
        var e164 = PhoneNumber.ToE164(from);
        if (e164 is null) return null;

        if (word is "HELP")
            return $"{ConfigHelper.SiteName}: reply STOP to stop texts. For help, email support at {_settings.FromAddress}.";

        if (word is not ("STOP" or "UNSUBSCRIBE" or "CANCEL" or "END" or "QUIT")) return null;

        var now = _dateService.CurrentDate;
        var matches = (await _context.Clinician.Where(x => x.Phone != null && x.DeletedAt == null).ToListAsync())
            .Where(x => PhoneNumber.ToE164(x.Phone) == e164)
            .Select(x => x.Id)
            .ToList();

        foreach (var preference in await _context.ContactPreference.Where(x => matches.Contains(x.ClinicianId) && x.SmsOptIn).ToListAsync())
        {
            preference.SmsOptIn = false;
            preference.SmsOptOutTimestamp = now;
        }

        await _context.SaveChangesAsync();
        return $"{ConfigHelper.SiteName}: you are unsubscribed and will get no more texts. Sign in to turn them back on.";
    }
}
