namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The <c>Messaging</c> configuration section. Two separate kill switches (standards section 20): <see cref="Enabled"/> stops
/// every send, <see cref="SmsEnabled"/> stops texts only. Secrets (SMTP password, Twilio token) are empty in every committed
/// file and supplied through the environment.
/// </summary>
public class MessagingSettings
{
    public bool Enabled { get; set; } = true;

    public bool SmsEnabled { get; set; } = true;

    /// <summary>Texts per agency per UTC day (a cost guard). Security messages are exempt.</summary>
    public int DailySmsCap { get; set; } = 500;

    /// <summary>Texts per clinician per UTC day. Security messages are exempt.</summary>
    public int ClinicianDailySmsCap { get; set; } = 2;

    /// <summary>Reminders are queued for this local hour range in the clinician's time zone (09:00 to 19:00 by default).</summary>
    public int QuietHoursEndLocalHour { get; set; } = 9;

    public int QuietHoursStartLocalHour { get; set; } = 19;

    /// <summary>Used when a clinician has no time zone and no state to derive one from.</summary>
    public string DefaultTimeZone { get; set; } = "America/New_York";

    /// <summary>Message bodies older than this are blanked by the retention sweep; the metadata stays.</summary>
    public int MessageBodyDays { get; set; } = 365;

    /// <summary>Base of every link in a message. Empty falls back to <c>PublicUrl</c> at the host level.</summary>
    public string PublicUrl { get; set; } = "http://localhost:5694";

    /// <summary>The sender's display name and the postal address CAN-SPAM requires in a reminder or request email.</summary>
    public string FromName { get; set; } = "Credential Vault";

    public string FromAddress { get; set; } = "no-reply@credentialvault.cc";

    public string PostalAddress { get; set; } = "Credential Vault, 100 Example Street, Suite 1, Anytown, USA (demonstration)";

    public SmtpSettings Smtp { get; set; } = new();

    public TwilioSettings Twilio { get; set; } = new();
}

public class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool UseStartTls { get; set; } = true;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}

public class TwilioSettings
{
    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string FromNumber { get; set; } = string.Empty;

    public bool IsConfigured
        => !string.IsNullOrWhiteSpace(AccountSid) && !string.IsNullOrWhiteSpace(AuthToken) && !string.IsNullOrWhiteSpace(FromNumber);
}
