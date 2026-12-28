namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// Phone helpers for SMS: the text provider takes E.164 numbers only, and a message is billed per segment.
/// </summary>
public static class PhoneNumber
{
    /// <summary>
    /// Normalises a US-style number to E.164 (<c>+15125550142</c>). Ten digits get <c>+1</c>, eleven digits starting with 1
    /// get <c>+</c>, and anything already starting with <c>+</c> keeps its digits. Anything else returns null: a number
    /// that cannot be dialled is not texted.
    /// </summary>
    public static string? ToE164(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var trimmed = raw.Trim();
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());

        if (trimmed.StartsWith('+'))
            return digits.Length is >= 8 and <= 15 ? "+" + digits : null;

        return digits.Length switch
        {
            10 => "+1" + digits,
            11 when digits[0] == '1' => "+" + digits,
            _ => null,
        };
    }

    /// <summary>The last four digits for display, e.g. <c>(•••) •••-0142</c>; the rest is never shown in a toast or a log.</summary>
    public static string Mask(string? e164)
    {
        if (string.IsNullOrEmpty(e164) || e164.Length < 4) return "(•••) •••-••••";
        return "(•••) •••-" + e164[^4..];
    }

    /// <summary>
    /// SMS segments for a body: 160 characters in one, 153 per segment once it needs more (GSM-7). A body with characters
    /// outside the basic set is counted at 70/67 (UCS-2), which is what the carriers bill.
    /// </summary>
    public static int Segments(string body)
    {
        if (string.IsNullOrEmpty(body)) return 0;
        var unicode = body.Any(c => c > 0x7E);
        var single = unicode ? 70 : 160;
        var multi = unicode ? 67 : 153;
        return body.Length <= single ? 1 : (int)Math.Ceiling(body.Length / (double)multi);
    }
}
