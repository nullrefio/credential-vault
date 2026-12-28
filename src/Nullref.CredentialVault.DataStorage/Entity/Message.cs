namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// The outbox: one email or text to one recipient. Unlike a fact table its <c>Status</c> is updated as the message moves
/// from Queued to Sent to Delivered. A message that carries a secret link (password reset, reference request, packet link) is
/// stored with the link redacted: the raw token is never written here.
/// </summary>
public class Message : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ToAddress = 254;
        public const int Subject = 300;
        public const int TemplateKey = 100;
        public const int ProviderMessageId = 100;
        public const int Error = 500;
        public const int RelatedEntityType = 50;
        public const int DedupeKey = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed, EnumConstraint(typeof(MessageChannelConstants))]
    public MessageChannelConstants Channel { get; set; } = MessageChannelConstants.Unknown;

    [Required, Indexed, EnumConstraint(typeof(MessageKindConstants))]
    public MessageKindConstants Kind { get; set; } = MessageKindConstants.Unknown;

    /// <summary>Set for a message to a clinician.</summary>
    [Indexed]
    public Guid? ClinicianId { get; set; }

    /// <summary>Bare id of a staff seat, for a message to staff. No foreign key.</summary>
    public Guid? StaffUserId { get; set; }

    /// <summary>An email address, or a phone number in E.164.</summary>
    [Required, MaxLength(MaxLengthValues.ToAddress)]
    public string ToAddress { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    /// <summary>The rendered text. Blanked by the retention sweep after <c>Messaging:MessageBodyDays</c>.</summary>
    [Required, MaxLengthUnbounded]
    public string Body { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.TemplateKey)]
    public string TemplateKey { get; set; } = string.Empty;

    [Required, Indexed, EnumConstraint(typeof(MessageStatusConstants))]
    public MessageStatusConstants Status { get; set; } = MessageStatusConstants.Unknown;

    [Indexed, MaxLength(MaxLengthValues.ProviderMessageId)]
    public string? ProviderMessageId { get; set; }

    [Required]
    public DateTime QueuedTimestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Not sent before this time (quiet hours move it to the next morning). Equal to the queued time when due at once.</summary>
    [Required]
    public DateTime SendAfterTimestamp { get; set; } = DateTime.UtcNow;

    public DateTime? SentTimestamp { get; set; }

    public DateTime? DeliveredTimestamp { get; set; }

    [MaxLength(MaxLengthValues.Error)]
    public string? Error { get; set; }

    [Required]
    public int AttemptCount { get; set; }

    /// <summary>Text segments as billed; 0 for an email.</summary>
    [Required]
    public int Segments { get; set; }

    [MaxLength(MaxLengthValues.RelatedEntityType)]
    public string? RelatedEntityType { get; set; }

    public Guid? RelatedEntityId { get; set; }

    /// <summary>Stops a sweep queueing the same reminder twice (credential, expiry date, window, channel).</summary>
    [Indexed, MaxLength(MaxLengthValues.DedupeKey)]
    public string? DedupeKey { get; set; }

    public DateTime? BodyPurgedTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician? Clinician { get; set; }
}
