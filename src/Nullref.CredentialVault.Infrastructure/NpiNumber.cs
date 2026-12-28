namespace Nullref.CredentialVault.Infrastructure;

/// <summary>NPI format check: ten digits whose Luhn sum, with the 80840 health-industry prefix, is a multiple of ten.</summary>
public static class NpiNumber
{
    public static bool IsValid(string? npi)
    {
        if (npi is null || npi.Length != 10 || npi.Any(c => !char.IsAsciiDigit(c)))
            return false;

        var digits = "80840" + npi;
        var sum = 0;
        var alternate = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var d = digits[i] - '0';
            if (alternate)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
            alternate = !alternate;
        }
        return sum % 10 == 0;
    }
}
