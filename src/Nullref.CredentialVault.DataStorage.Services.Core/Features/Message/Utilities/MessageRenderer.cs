using System.Text.RegularExpressions;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;

/// <summary>Pure helpers for turning a template into text and for deciding when a message may go out.</summary>
public static partial class MessageRenderer
{
    /// <summary>What a stored body shows in place of a secret link. The real link is in the email, never in the database.</summary>
    public const string RedactedLink = "[private link, not stored]";

    public const string SmsFooter = "Reply STOP to opt out, HELP for help.";

    [GeneratedRegex(@"\{\{\s*([A-Za-z][A-Za-z0-9]*)\s*\}\}")]
    private static partial Regex PlaceholderPattern();

    /// <summary>Replaces <c>{{name}}</c> with its value; a name with no value becomes empty rather than leaving braces in a message.</summary>
    public static string Render(string template, IReadOnlyDictionary<string, string> values)
        => PlaceholderPattern().Replace(template, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : string.Empty);

    /// <summary>The placeholder names a template text uses.</summary>
    public static IReadOnlyList<string> PlaceholdersIn(string template)
        => PlaceholderPattern().Matches(template).Select(m => m.Groups[1].Value).Distinct().ToList();

    /// <summary>
    /// A text that says who it is from and how to stop (carrier and TCPA rules): prefixed with the sender if the template did not,
    /// and ending with the STOP and HELP line.
    /// </summary>
    public static string ForSms(string body, string siteName)
    {
        var text = body.Trim();
        if (!text.StartsWith(siteName, StringComparison.OrdinalIgnoreCase)) text = $"{siteName}: {text}";
        if (!text.Contains("STOP", StringComparison.OrdinalIgnoreCase)) text = $"{text} {SmsFooter}";
        return text;
    }

    /// <summary>CAN-SPAM: a postal address and a one-click way to change email preferences on every non-transactional email.</summary>
    public static string WithEmailFooter(string body, string postalAddress, string preferencesUrl)
        => $"{body.TrimEnd()}\n\n--\n{postalAddress}\nTo change which emails you get: {preferencesUrl}";

    /// <summary>
    /// The earliest time a message may go out: <paramref name="utcNow"/> when it is inside the allowed local hours, otherwise the
    /// start of the next allowed window in the recipient's zone.
    /// </summary>
    public static DateTime NextAllowed(DateTime utcNow, DateTimeZone zone, int windowStartHour, int windowEndHour)
    {
        var instant = Instant.FromDateTimeUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        var local = instant.InZone(zone).LocalDateTime;

        if (local.Hour >= windowStartHour && local.Hour < windowEndHour) return utcNow;

        var day = local.Hour >= windowEndHour ? local.Date.PlusDays(1) : local.Date;
        var start = day.At(new LocalTime(windowStartHour, 0));
        return zone.AtLeniently(start).ToDateTimeUtc();
    }

    /// <summary>Resolves an IANA name; an unknown one falls back to <paramref name="fallback"/>, then to UTC.</summary>
    public static DateTimeZone Zone(string? name, string? fallback)
    {
        var provider = DateTimeZoneProviders.Tzdb;
        foreach (var candidate in new[] { name, fallback })
            if (!string.IsNullOrWhiteSpace(candidate) && provider.GetZoneOrNull(candidate.Trim()) is { } zone)
                return zone;
        return DateTimeZone.Utc;
    }

    /// <summary>The main time zone of a US state (a state split across zones gets the larger part).</summary>
    public static string? ZoneForState(string? state) => state?.Trim().ToUpperInvariant() switch
    {
        "CT" or "DE" or "DC" or "FL" or "GA" or "ME" or "MD" or "MA" or "MI" or "NH" or "NJ" or "NY" or "NC" or "OH" or "PA" or "RI"
            or "SC" or "VT" or "VA" or "WV" or "IN" or "KY" => "America/New_York",
        "AL" or "AR" or "IL" or "IA" or "KS" or "LA" or "MN" or "MS" or "MO" or "NE" or "ND" or "OK" or "SD" or "TN" or "TX" or "WI"
            => "America/Chicago",
        "CO" or "ID" or "MT" or "NM" or "UT" or "WY" => "America/Denver",
        "AZ" => "America/Phoenix",
        "CA" or "NV" or "OR" or "WA" => "America/Los_Angeles",
        "AK" => "America/Anchorage",
        "HI" => "Pacific/Honolulu",
        _ => null,
    };
}
