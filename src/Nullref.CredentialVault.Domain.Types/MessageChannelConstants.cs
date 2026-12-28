namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// How a message is delivered. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum MessageChannelConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Email")]
    [Description("Sent as an email")]
    Email = 1,

    [Display(Name = "Text")]
    [Description("Sent as a text message")]
    Sms = 2,
}
