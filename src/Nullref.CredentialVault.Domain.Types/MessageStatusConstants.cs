namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a message is in the outbox. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum MessageStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Queued")]
    [Description("Waiting to be sent")]
    Queued = 1,

    [Display(Name = "Sent")]
    [Description("Handed to the provider")]
    Sent = 2,

    [Display(Name = "Delivered")]
    [Description("The provider confirmed delivery")]
    Delivered = 3,

    [Display(Name = "Failed")]
    [Description("The provider could not deliver it")]
    Failed = 4,

    [Display(Name = "Bounced")]
    [Description("The recipient address bounced")]
    Bounced = 5,

    [Display(Name = "Opted out")]
    [Description("Not sent: the recipient opted out")]
    OptedOut = 6,
}
