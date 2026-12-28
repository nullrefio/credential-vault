using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;

namespace Nullref.CredentialVault.Infrastructure.Reports;

/// <summary>Writes a header row and string rows as UTF-8 CSV. Every cell goes through <see cref="CsvFormulaSanitizer"/>.</summary>
public static class ReportCsv
{
    public static byte[] Write(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        using var stream = new MemoryStream();
        // Every field is quoted, so a line break inside a cell can never end the row. A byte-order mark makes Excel read accented names as UTF-8.
        using (var writer = new StreamWriter(stream, new UTF8Encoding(true), leaveOpen: true))
        using (var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture) { NewLine = "\r\n", ShouldQuote = _ => true }))
        {
            foreach (var header in headers)
            {
                csv.WriteField(CsvFormulaSanitizer.Sanitize(header));
            }

            csv.NextRecord();
            foreach (var row in rows)
            {
                foreach (var cell in row)
                {
                    csv.WriteField(CsvFormulaSanitizer.Sanitize(cell));
                }

                csv.NextRecord();
            }
        }

        return stream.ToArray();
    }
}
