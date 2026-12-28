namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// What became of one message request for one channel: queued, or the reason it was not. Stored nowhere (it is an answer, not a
/// column), but the numeric values are contractual because the website receives them: append, never renumber or reuse.
/// </summary>
public enum MessageOutcomeConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Queued")]
    [Description("The message was written to the outbox")]
    Queued = 1,

    [Display(Name = "Opted out")]
    [Description("Not sent: the recipient has turned this channel off")]
    OptedOut = 2,

    [Display(Name = "No address")]
    [Description("Not sent: there is no usable email address or phone number")]
    NoAddress = 3,

    [Display(Name = "Limit reached")]
    [Description("Not sent: the daily text limit for the recipient or the agency was reached")]
    LimitReached = 4,

    [Display(Name = "Already sent")]
    [Description("Not sent again: the same reminder was already queued")]
    Duplicate = 5,

    [Display(Name = "No template")]
    [Description("Not sent: there is no active template for this message")]
    NoTemplate = 6,

    [Display(Name = "Channel off")]
    [Description("Not sent: this channel is switched off for the agency")]
    ChannelOff = 7,
}
