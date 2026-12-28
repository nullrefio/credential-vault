using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;

/// <summary>One outbox row as staff see it. A message that carried a secret link shows <c>[private link, not stored]</c> in its place.</summary>
[ReadOnly(true)]
public class MessageModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Message.Id))]
    public Guid MessageId { get; internal set; }

    [Required]
    [EnumDataType(typeof(MessageChannelConstants))]
    [Sortable(MappedField = nameof(DbEntity.Message.Channel))]
    public MessageChannelConstants Channel { get; internal set; }

    [Required]
    [EnumDataType(typeof(MessageKindConstants))]
    [Sortable(MappedField = nameof(DbEntity.Message.Kind))]
    public MessageKindConstants Kind { get; internal set; }

    public Guid? ClinicianId { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName + DbEntity.Clinician.MaxLengthValues.LastName + 1)]
    public string? ClinicianName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Message.MaxLengthValues.ToAddress)]
    public string ToAddress { get; internal set; }

    [MaxLength(DbEntity.Message.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    /// <summary>Empty once the retention sweep has blanked the text.</summary>
    [MaxLength(10000)]
    public string Body { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Message.MaxLengthValues.TemplateKey)]
    public string TemplateKey { get; internal set; }

    [Required]
    [EnumDataType(typeof(MessageStatusConstants))]
    [Sortable(MappedField = nameof(DbEntity.Message.Status))]
    public MessageStatusConstants Status { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.Message.QueuedTimestamp))]
    public LocalDateTime QueuedTimestamp { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime SendAfterTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? SentTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? DeliveredTimestamp { get; internal set; }

    [MaxLength(DbEntity.Message.MaxLengthValues.Error)]
    public string? Error { get; internal set; }

    [Required]
    public int Segments { get; internal set; }

    [MaxLength(DbEntity.Message.MaxLengthValues.RelatedEntityType)]
    public string? RelatedEntityType { get; internal set; }

    public Guid? RelatedEntityId { get; internal set; }
}

public class MessageQueryModel : PagingCriteriaModel, IValidatableObject
{
    public Guid? ClinicianId { get; set; }

    [EnumDataType(typeof(MessageChannelConstants))]
    public MessageChannelConstants? Channel { get; set; }

    public List<MessageStatusConstants>? StatusFilter { get; set; }

    [EnumDataType(typeof(MessageKindConstants))]
    public MessageKindConstants? Kind { get; set; }

    /// <summary>Only messages about this record, e.g. a reference request or a credential.</summary>
    [MaxLength(DbEntity.Message.MaxLengthValues.RelatedEntityType)]
    public string? RelatedEntityType { get; set; }

    public Guid? RelatedEntityId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>How many messages are in each status, for the outbox page header.</summary>
[ReadOnly(true)]
public class MessageCountsModel : AbstractValidatableModel, IModel
{
    public Dictionary<string, int> ByStatus { get; internal set; } = [];
}

/// <summary>Staff compose a one-off to a clinician, from a template or in their own words.</summary>
public class CreateMessageModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    /// <summary>A built-in template key to send. Leave empty to write the text yourself.</summary>
    [MaxLength(DbEntity.Message.MaxLengthValues.TemplateKey)]
    public string? TemplateKey { get; set; }

    [MaxLength(DbEntity.Message.MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    [MaxLength(2000)]
    public string? Body { get; set; }

    /// <summary>Email, text or both. Defaults to email. A text goes only to a clinician who agreed to texts.</summary>
    public List<MessageChannelConstants>? Channels { get; set; }

    /// <summary>A credential, for a renewal reminder.</summary>
    public Guid? CredentialId { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TemplateKey) && string.IsNullOrWhiteSpace(Body))
            yield return new ValidationResult("Pick a template or write a message.", [nameof(Body)]);

        if (Channels is { Count: > 0 } && Channels.Any(c => c is not (MessageChannelConstants.Email or MessageChannelConstants.Sms)))
            yield return new ValidationResult("Choose email, text or both.", [nameof(Channels)]);
    }
}

/// <summary>What happened to each channel of a send, for the confirmation toast.</summary>
[ReadOnly(true)]
public class MessageSendResultModel : AbstractValidatableModel, IModel
{
    public List<MessageSendChannelModel> Channels { get; internal set; } = [];
}

[ReadOnly(true)]
public class MessageSendChannelModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(MessageChannelConstants))]
    public MessageChannelConstants Channel { get; internal set; }

    [Required]
    [EnumDataType(typeof(MessageOutcomeConstants))]
    public MessageOutcomeConstants Outcome { get; internal set; }

    public Guid? MessageId { get; internal set; }

    /// <summary>The address as it may be shown: the email, or the phone with all but the last four digits hidden.</summary>
    [MaxLength(DbEntity.Message.MaxLengthValues.ToAddress)]
    public string? To { get; internal set; }

    [MaxLength(200)]
    public string? Reason { get; internal set; }
}

[ReadOnly(true)]
public class MessageTemplateModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.MessageTemplate.Id))]
    public Guid TemplateId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Key)]
    [Sortable(MappedField = nameof(DbEntity.MessageTemplate.Key))]
    public string Key { get; internal set; }

    [Required]
    [EnumDataType(typeof(MessageChannelConstants))]
    public MessageChannelConstants Channel { get; internal set; }

    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    [Required]
    [MaxLength(4000)]
    public string Body { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    /// <summary>What the template is for, in a few words.</summary>
    [MaxLength(200)]
    public string? Description { get; internal set; }

    /// <summary>The <c>{{placeholders}}</c> this template may use.</summary>
    public List<string> Placeholders { get; internal set; } = [];
}

/// <summary>An Admin edits the words of a template. The key, channel and the placeholders it may use are fixed.</summary>
public class UpdateMessageTemplateModel : IValidatableObject, IModel
{
    [Required]
    public Guid TemplateId { get; set; }

    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    [Required]
    [MaxLength(4000)]
    public string Body { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>A one-off test of a template, to the signed-in staff member's own address, filled with sample values.</summary>
public class PreviewMessageTemplateModel : IValidatableObject, IModel
{
    [Required]
    public Guid TemplateId { get; set; }

    /// <summary>When set, previews this unsaved text instead of the stored one.</summary>
    [MaxLength(DbEntity.MessageTemplate.MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    [MaxLength(4000)]
    public string? Body { get; set; }

    /// <summary>True to also email the preview to the caller.</summary>
    [Required]
    public bool SendToMe { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

[ReadOnly(true)]
public class MessagePreviewModel : AbstractValidatableModel, IModel
{
    [MaxLength(DbEntity.Message.MaxLengthValues.Subject)]
    public string? Subject { get; internal set; }

    [MaxLength(10000)]
    public string Body { get; internal set; }

    [Required]
    public bool Sent { get; internal set; }
}

/// <summary>How a clinician may be contacted.</summary>
[ReadOnly(true)]
public class ContactPreferenceModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    public bool EmailOptIn { get; internal set; }

    [Required]
    public bool SmsOptIn { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? SmsOptInTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? SmsOptOutTimestamp { get; internal set; }

    /// <summary>The mobile number on the record, hidden but for the last four digits; null when there is none.</summary>
    [MaxLength(50)]
    public string? PhoneMasked { get; internal set; }

    [Required]
    public bool HasUsablePhone { get; internal set; }

    /// <summary>The wording the clinician agrees to when they turn texts on. Shown unchanged next to the switch.</summary>
    [Required]
    [MaxLength(DbEntity.ContactPreference.MaxLengthValues.SmsConsentText)]
    public string SmsConsentText { get; internal set; }
}

public class UpdateContactPreferenceModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    [Required]
    public bool EmailOptIn { get; set; } = true;

    [Required]
    public bool SmsOptIn { get; set; }

    /// <summary>The mobile number to text. Only the clinician can change it here.</summary>
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    public string? Phone { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Phone) && PhoneNumber.ToE164(Phone) is null)
            yield return new ValidationResult("Enter a phone number with area code, for example 512-555-0142.", [nameof(Phone)]);
    }
}
