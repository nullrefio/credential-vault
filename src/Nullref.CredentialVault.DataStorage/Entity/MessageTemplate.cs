namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// The text of a message, with <c>{{placeholders}}</c>. Seeded with plain, friendly copy; an Admin can edit the words but not the
/// key. One row per key and channel (a reminder has an email and a text version).
/// </summary>
public class MessageTemplate : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Key = 100;
        public const int Subject = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, MaxLength(MaxLengthValues.Key)]
    [Indexed(name: "MessageTemplateKeyChannel", columnIndex: 0, isUnique: true)]
    public string Key { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(MessageChannelConstants))]
    [Indexed(name: "MessageTemplateKeyChannel", columnIndex: 1, isUnique: true)]
    public MessageChannelConstants Channel { get; set; } = MessageChannelConstants.Unknown;

    /// <summary>Email only.</summary>
    [MaxLength(MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    [Required, MaxLengthUnbounded]
    public string Body { get; set; } = string.Empty;

    [Required]
    public bool IsActive { get; set; } = true;
}
