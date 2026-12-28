namespace Nullref.CredentialVault.Infrastructure;

/// <summary>One built-in template: what the seeder writes, and what a send falls back to when no row exists.</summary>
public sealed record TemplateDefinition(string Key, MessageChannelConstants Channel, string Description, string Subject, string Body, string[] Placeholders);

/// <summary>
/// The shipped wording. Plain, friendly, signed "Credential Vault". An Admin can edit the text of a row but never its key
/// or which placeholders it may use (<see cref="Allowed"/>), so a typo cannot ship a broken link.
/// </summary>
public static class MessageTemplateDefaults
{
    public const string PasswordReset = "password-reset";
    public const string ReferenceRequest = "reference-request";
    public const string StaffAlert = "staff-alert";
    public const string RenewalReminder = "renewal-reminder";
    public const string MissingItems = "missing-items";
    public const string ChecklistRequest = "checklist-request";
    public const string AttestationRequest = "attestation-request";
    public const string ScreeningInvite = "screening-invite";
    public const string PacketLink = "packet-link";
    public const string Custom = "custom";

    /// <summary>Available in every template, filled by the sender.</summary>
    public static readonly string[] Common = ["siteName", "signOff"];

    private const string SignOff = "Credential Vault";

    public static readonly IReadOnlyList<TemplateDefinition> All =
    [
        new(PasswordReset, MessageChannelConstants.Email, "Sent when someone asks to reset a password",
            "Reset your Credential Vault password",
            "Hello {{name}},\n\nSomeone asked to reset the password for your Credential Vault account. Use this link within {{minutes}} minutes:\n\n{{link}}\n\nIf this was not you, ignore this message and your password stays as it is.\n\n{{signOff}}",
            ["name", "minutes", "link"]),

        new(ReferenceRequest, MessageChannelConstants.Email, "Sent to a referee with their private link",
            "{{clinicianName}} asked you for a reference",
            "Hello {{name}},\n\n{{clinicianName}} listed you as a reference. It takes about five minutes, needs no account, and the link works once until {{expires}}:\n\n{{link}}\n\nThank you for your time.\n\n{{signOff}}",
            ["name", "clinicianName", "expires", "link"]),

        new(StaffAlert, MessageChannelConstants.Email, "Sent to Admins and Credentialers when an alert is raised",
            "Credential Vault alert: {{alertType}}",
            "Hello {{name}},\n\n{{message}}\n\nOpen the alerts page to review it and mark it seen:\n{{link}}\n\n{{signOff}}",
            ["name", "alertType", "message", "link"]),

        new(RenewalReminder, MessageChannelConstants.Email, "Reminds a clinician that a credential is about to expire",
            "Your {{credential}} expires in {{days}} days",
            "Hello {{firstName}},\n\nYour {{credential}} expires on {{expires}}, {{days}} days from now. Renewing early keeps you clear to start your next assignment. When you have the new document, add it to your record here:\n\n{{link}}\n\nThank you,\n{{signOff}}",
            ["firstName", "credential", "expires", "days", "link"]),
        new(RenewalReminder, MessageChannelConstants.Sms, "Reminds a clinician that a credential is about to expire (text)",
            string.Empty,
            "Credential Vault: your {{credential}} expires {{expires}} ({{days}} days). Update it: {{link}}",
            ["credential", "expires", "days", "link"]),

        new(MissingItems, MessageChannelConstants.Email, "Asks a clinician for the items an assignment still needs",
            "What we still need for {{facility}}",
            "Hello {{firstName}},\n\nTo get you cleared for {{facility}} starting {{startDate}}, we still need:\n\n{{items}}\n\nYou can upload each one here:\n{{link}}\n\nThank you,\n{{signOff}}",
            ["firstName", "facility", "startDate", "items", "link"]),
        new(MissingItems, MessageChannelConstants.Sms, "Asks a clinician for the items an assignment still needs (text)",
            string.Empty,
            "Credential Vault: we still need {{count}} item(s) for {{facility}} starting {{startDate}}. See the list: {{link}}",
            ["count", "facility", "startDate", "link"]),

        new(ChecklistRequest, MessageChannelConstants.Email, "Asks a clinician to complete a skills checklist",
            "Please complete your {{checklist}} skills checklist",
            "Hello {{firstName}},\n\nFacilities ask to see a skills checklist before you start. Yours takes about ten minutes:\n\n{{link}}\n\nThank you,\n{{signOff}}",
            ["firstName", "checklist", "link"]),
        new(ChecklistRequest, MessageChannelConstants.Sms, "Asks a clinician to complete a skills checklist (text)",
            string.Empty,
            "Credential Vault: please complete your {{checklist}} skills checklist (about 10 minutes): {{link}}",
            ["checklist", "link"]),

        new(AttestationRequest, MessageChannelConstants.Email, "Asks a clinician to read and sign an attestation",
            "Please read and sign: {{attestation}}",
            "Hello {{firstName}},\n\nThere is a short document for you to read and sign: {{attestation}}.\n\n{{link}}\n\nThank you,\n{{signOff}}",
            ["firstName", "attestation", "link"]),
        new(AttestationRequest, MessageChannelConstants.Sms, "Asks a clinician to read and sign an attestation (text)",
            string.Empty,
            "Credential Vault: please read and sign \"{{attestation}}\": {{link}}",
            ["attestation", "link"]),

        new(ScreeningInvite, MessageChannelConstants.Email, "Invites a clinician to a background check or drug screen",
            "Your {{screening}} is ready to start",
            "Hello {{firstName}},\n\nYour {{screening}} is ready. Please follow the vendor's link to begin:\n\n{{link}}\n\nThank you,\n{{signOff}}",
            ["firstName", "screening", "link"]),
        new(ScreeningInvite, MessageChannelConstants.Sms, "Invites a clinician to a background check or drug screen (text)",
            string.Empty,
            "Credential Vault: your {{screening}} is ready to start: {{link}}",
            ["screening", "link"]),

        new(PacketLink, MessageChannelConstants.Email, "Sends a credential packet link to a facility contact",
            "Credential packet for {{clinicianName}}",
            "Hello,\n\n{{senderName}} shared a credential packet for {{clinicianName}} with you. The statuses are checked each time you open it, and the link works until {{expires}}:\n\n{{link}}\n\n{{signOff}}",
            ["clinicianName", "senderName", "expires", "link"]),
    ];

    public static TemplateDefinition? Find(string key, MessageChannelConstants channel)
        => All.FirstOrDefault(x => x.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && x.Channel == channel);

    /// <summary>The placeholders a template may use: its own plus <see cref="Common"/>. Null for a key that is not built in.</summary>
    public static IReadOnlyCollection<string>? Allowed(string key)
    {
        var definitions = All.Where(x => x.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).ToList();
        return definitions.Count == 0
            ? null
            : definitions.SelectMany(x => x.Placeholders).Concat(Common).Distinct().ToList();
    }

    public static string SignOffText => SignOff;
}
