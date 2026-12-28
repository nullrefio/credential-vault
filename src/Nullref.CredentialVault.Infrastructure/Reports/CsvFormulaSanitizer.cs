namespace Nullref.CredentialVault.Infrastructure.Reports;

/// <summary>
/// Stops a spreadsheet treating a text cell as a formula (standards section 12). A cell that starts, after any leading whitespace, with
/// <c>=</c>, <c>+</c>, <c>-</c> or <c>@</c> is prefixed with an apostrophe.
/// </summary>
public static class CsvFormulaSanitizer
{
    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var first = value.TrimStart();
        return first.Length > 0 && first[0] is '=' or '+' or '-' or '@' ? "'" + value : value;
    }
}
