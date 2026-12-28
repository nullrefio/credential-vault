using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;

public static class Extensions
{
    public static MessageModel ToModel(this DbEntity.Message item)
        => new()
        {
            MessageId = item.Id,
            Channel = item.Channel,
            Kind = item.Kind,
            ClinicianId = item.ClinicianId,
            ClinicianName = item.Clinician is null ? null : $"{item.Clinician.FirstName} {item.Clinician.LastName}".Trim(),
            // A phone number is shown with all but its last four digits, in the list and in the dialog alike.
            ToAddress = item.Channel == MessageChannelConstants.Sms ? PhoneNumber.Mask(item.ToAddress) : item.ToAddress,
            Subject = item.Subject,
            Body = item.Body,
            TemplateKey = item.TemplateKey,
            Status = item.Status,
            QueuedTimestamp = item.QueuedTimestamp.ToLocalDateTime(),
            SendAfterTimestamp = item.SendAfterTimestamp.ToLocalDateTime(),
            SentTimestamp = item.SentTimestamp?.ToLocalDateTime(),
            DeliveredTimestamp = item.DeliveredTimestamp?.ToLocalDateTime(),
            Error = item.Error,
            Segments = item.Segments,
            RelatedEntityType = item.RelatedEntityType,
            RelatedEntityId = item.RelatedEntityId,
        };

    public static MessageTemplateModel ToModel(this DbEntity.MessageTemplate item)
    {
        var builtIn = MessageTemplateDefaults.Find(item.Key, item.Channel);
        return new()
        {
            TemplateId = item.Id,
            Key = item.Key,
            Channel = item.Channel,
            Subject = item.Subject,
            Body = item.Body,
            IsActive = item.IsActive,
            Description = builtIn?.Description,
            Placeholders = (builtIn?.Placeholders ?? []).Concat(MessageTemplateDefaults.Common).Distinct().ToList(),
        };
    }

    /// <summary>A clinician's contact preferences. <paramref name="preference"/> is null until the clinician has one: the defaults are email on, texts off.</summary>
    public static ContactPreferenceModel ToModel(this DbEntity.Clinician clinician, DbEntity.ContactPreference? preference)
    {
        var e164 = PhoneNumber.ToE164(clinician.Phone);
        return new ContactPreferenceModel
        {
            ClinicianId = clinician.Id,
            EmailOptIn = preference?.EmailOptIn ?? true,
            SmsOptIn = preference?.SmsOptIn ?? false,
            SmsOptInTimestamp = preference?.SmsOptInTimestamp?.ToLocalDateTime(),
            SmsOptOutTimestamp = preference?.SmsOptOutTimestamp?.ToLocalDateTime(),
            PhoneMasked = e164 is null ? null : PhoneNumber.Mask(e164),
            HasUsablePhone = e164 is not null,
            SmsConsentText = Services.MessageService.SmsConsentText,
        };
    }
}
