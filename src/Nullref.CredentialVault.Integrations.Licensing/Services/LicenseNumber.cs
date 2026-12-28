namespace Nullref.CredentialVault.Integrations.Licensing.Services;

/// <summary>
/// The license-number normalisation NpiData applies to its state-board files, so a number typed by a person matches the
/// board row: upper case, letters and digits only, leading zeros of the numeric part dropped (<c>A 012345</c> and
/// <c>a12345</c> are <c>A12345</c>; <c>0050505</c> is <c>50505</c>; <c>0</c> stays <c>0</c>). It never joins numbers that differ
/// in letters or in non-zero digits.
/// </summary>
public static class LicenseNumber
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var cleaned = new string(value.Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
        var split = 0;
        while (split < cleaned.Length && char.IsAsciiLetter(cleaned[split])) split++;

        var prefix = cleaned[..split];
        var digits = cleaned[split..].TrimStart('0');
        if (digits.Length == 0 && cleaned[split..].Length > 0) digits = "0";
        return prefix + digits;
    }
}
