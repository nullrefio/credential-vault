using System.Text;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.Infrastructure.Tests.Reports;

public class ReportsTests
{
    private static ReportDocument Sample(int rows = 3) => new()
    {
        Title = "Expirations",
        Subtitle = "Next 90 days",
        AgencyName = "Northline Staffing",
        GeneratedBy = "Priya Natarajan",
        GeneratedAtUtc = new DateTime(2026, 10, 27, 12, 0, 0, DateTimeKind.Utc),
        Sections =
        [
            new ReportSection
            {
                Heading = "Credentials",
                Paragraphs = ["Every credential that expires in the period."],
                Table = new ReportTable
                {
                    Headers = ["Clinician", "Credential", "Expires"],
                    Rows = Enumerable.Range(1, rows).Select(i => new List<string> { $"Clinician {i}", "State license", "2027-01-0" + (i % 9 + 1) }).ToList(),
                },
            },
        ],
    };

    [Fact]
    public void Pdf_IsAValidPdf_AndLongTablesRunOverPages()
    {
        var renderer = new QuestPdfRenderer();

        var small = renderer.Render(Sample());
        var long_ = renderer.Render(Sample(rows: 200));

        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(small, 0, 5));
        Assert.True(small.Length > 1000);
        Assert.True(long_.Length > small.Length);
    }

    [Fact]
    public void ContentHash_FollowsTheContent_NotWhoMadeItOrWhen()
    {
        var a = Sample();
        var b = Sample();
        b.GeneratedBy = "Someone else";
        b.GeneratedAtUtc = b.GeneratedAtUtc.AddDays(3);
        var c = Sample();
        c.Sections[0].Table!.Rows[0][0] = "Changed";

        Assert.Equal(a.ContentHash(), b.ContentHash());
        Assert.NotEqual(a.ContentHash(), c.ContentHash());
        Assert.Equal(64, a.ContentHash().Length);
    }

    [Theory]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("+1 555", "'+1 555")]
    [InlineData("-2", "'-2")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("  =x", "'  =x")]
    [InlineData("Plain text", "Plain text")]
    [InlineData("", "")]
    public void Sanitize_PrefixesAnythingASpreadsheetWouldRunAsAFormula(string input, string expected)
        => Assert.Equal(expected, CsvFormulaSanitizer.Sanitize(input));

    [Fact]
    public void Csv_QuotesCommasAndNewlines_AndSanitisesEveryCell()
    {
        var bytes = ReportCsv.Write(["Name", "Note"], [["O'Neil, Pat", "=1+1"], ["Line\nbreak", "ok"]]);
        var text = Encoding.UTF8.GetString(bytes).TrimStart('﻿');

        Assert.StartsWith("\"Name\",\"Note\"\r\n", text);
        Assert.Contains("\"O'Neil, Pat\",\"'=1+1\"", text);
        Assert.Contains("\"Line\nbreak\",\"ok\"", text);
        Assert.Equal(0xEF, bytes[0]);
    }
}
