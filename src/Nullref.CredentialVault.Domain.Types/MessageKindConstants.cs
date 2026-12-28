namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Why a message was sent. Security kinds are exempt from quiet hours, caps and opt-outs. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum MessageKindConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Password reset")]
    [Description("A password reset link (security)")]
    PasswordReset = 1,

    [Display(Name = "Reference request")]
    [Description("A referee's private link")]
    ReferenceRequest = 2,

    [Display(Name = "Staff alert")]
    [Description("An alert raised for staff")]
    StaffAlert = 3,

    [Display(Name = "Renewal reminder")]
    [Description("A credential is about to expire")]
    RenewalReminder = 4,

    [Display(Name = "Missing items request")]
    [Description("Items needed for an assignment")]
    MissingItemsRequest = 5,

    [Display(Name = "Checklist request")]
    [Description("A skills checklist to complete")]
    ChecklistRequest = 6,

    [Display(Name = "Attestation request")]
    [Description("An attestation to read and sign")]
    AttestationRequest = 7,

    [Display(Name = "Screening invite")]
    [Description("An invitation to a background check or drug screen")]
    ScreeningInvite = 8,

    [Display(Name = "Packet link")]
    [Description("A credential packet link for a facility contact")]
    PacketLink = 9,

    [Display(Name = "Custom")]
    [Description("Written by staff")]
    Custom = 10,
}
