using System.Security.Cryptography;
using System.Text;

namespace Nullref.CredentialVault.Infrastructure.Reports;

/// <summary>A table in a report: a header row and string cells, already formatted for reading.</summary>
public class ReportTable
{
    public List<string> Headers { get; set; } = [];

    public List<List<string>> Rows { get; set; } = [];
}

/// <summary>One titled part of a report: some paragraphs and optionally a table.</summary>
public class ReportSection
{
    public string Heading { get; set; } = string.Empty;

    public List<string> Paragraphs { get; set; } = [];

    public ReportTable? Table { get; set; }
}

/// <summary>
/// A report described without any layout, so the same content can be written as CSV, rendered as PDF or shown on screen.
/// The renderer decides how it looks; this decides what it says.
/// </summary>
public class ReportDocument
{
    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    public string AgencyName { get; set; } = string.Empty;

    public string GeneratedBy { get; set; } = string.Empty;

    public DateTime GeneratedAtUtc { get; set; }

    /// <summary>Wide tables read better sideways.</summary>
    public bool Landscape { get; set; }

    public List<ReportSection> Sections { get; set; } = [];

    /// <summary>
    /// SHA-256 of everything the report says (not who generated it or when), as lower-case hex. It is printed in the footer, so a
    /// reader can see two copies carry the same content. A file cannot contain its own hash, so the hash of the finished file is
    /// stored in the export log instead.
    /// </summary>
    public string ContentHash()
    {
        var text = new StringBuilder();
        text.Append(Title).Append('\n').Append(Subtitle).Append('\n');
        foreach (var section in Sections)
        {
            text.Append(section.Heading).Append('\n');
            foreach (var paragraph in section.Paragraphs)
            {
                text.Append(paragraph).Append('\n');
            }

            if (section.Table is null)
            {
                continue;
            }

            text.Append(string.Join('\t', section.Table.Headers)).Append('\n');
            foreach (var row in section.Table.Rows)
            {
                text.Append(string.Join('\t', row)).Append('\n');
            }
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }
}
