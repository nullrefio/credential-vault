using NodaTime;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Utilities;

/// <summary>One credential in a packet with the check that backs it, as the PDF needs it.</summary>
public sealed record PacketCertificate(
    CredentialTypeConstants Type,
    string? IssuingBody,
    string? IssuingState,
    string? Number,
    LocalDate? ExpiryDate,
    CredentialStatusConstants Status,
    VerificationSourceConstants? Source,
    LocalDateTime? CheckedTimestamp,
    bool Automatic,
    string? EvidenceHash,
    IReadOnlyList<string>? Summary = null,
    PacketSignature? Signature = null);

/// <summary>The clinician's own signature behind a checklist or attestation: who, when and the hash of what was signed.</summary>
public sealed record PacketSignature(string TypedName, LocalDateTime SignedAt, string ContentSha256);

/// <summary>
/// The packet as a PDF (Part E3): a cover page listing the credentials, then one verification record per credential saying what was
/// checked, against which source, when, by whom and the hash of the evidence. The wording states what was checked; it does not
/// certify or approve anything. Staff are not named, so the same document is safe to give to a facility.
/// </summary>
public static class PacketPdf
{
    private static string Day(LocalDate? value) => value is { } day ? day.ToString("yyyy-MM-dd", null) : "—";

    private static string Label(CredentialTypeConstants type, string? issuingState) => issuingState is null ? type.ToString() : $"{type} ({issuingState})";

    public static ReportDocument ToDocument(string title, string clinicianName, string? npi, string? note, LocalDateTime expires, LocalDateTime asOf, IReadOnlyList<PacketCertificate> items)
    {
        var document = new ReportDocument
        {
            Title = title,
            Subtitle = $"Credential packet for {clinicianName}{(npi is null ? string.Empty : $" (NPI {npi})")}",
        };

        var summary = new ReportSection { Heading = "Summary" };
        if (!string.IsNullOrWhiteSpace(note))
            summary.Paragraphs.Add(note);
        summary.Paragraphs.Add($"Status as of {asOf.ToString("yyyy-MM-dd HH:mm", null)}. The link to this packet expires {expires.ToString("yyyy-MM-dd", null)}.");
        summary.Paragraphs.Add($"{items.Count} credentials. Each is followed by a record of the check made against its issuing source.");
        summary.Table = new ReportTable
        {
            Headers = ["Type", "Issued by", "Number", "Expires", "Status"],
            Rows = items.Select(x => new List<string> { Label(x.Type, x.IssuingState), x.IssuingBody ?? "—", x.Number ?? "—", Day(x.ExpiryDate), x.Status.ToString() }).ToList(),
        };
        document.Sections.Add(summary);

        foreach (var item in items)
        {
            var rows = new List<List<string>>
            {
                new() { "Credential", Label(item.Type, item.IssuingState) },
                new() { "Number", item.Number ?? "—" },
                new() { "Checked against", item.Source?.ToString() ?? "No check on record" },
                new() { "Result", item.Source is null ? "—" : "Verified" },
                new() { "Checked at", item.CheckedTimestamp is { } at ? at.ToString("yyyy-MM-dd HH:mm", null) : "—" },
                new() { "Checked by", item.Source is null ? "—" : item.Automatic ? "Automatic check" : "Credentialing staff" },
                new() { "Evidence hash (SHA-256)", item.EvidenceHash ?? "—" },
            };
            if (item.Summary is { Count: > 0 })
                rows.Add(new() { "Skills summary", string.Join("; ", item.Summary) });
            if (item.Signature is { } signed)
            {
                rows.Add(new() { "Signed by", signed.TypedName });
                rows.Add(new() { "Signed at", signed.SignedAt.ToString("yyyy-MM-dd HH:mm", null) });
                rows.Add(new() { "Signature content hash (SHA-256)", signed.ContentSha256 });
            }

            document.Sections.Add(new ReportSection
            {
                Heading = $"Verification record: {Label(item.Type, item.IssuingState)}",
                Table = new ReportTable { Headers = ["Field", "Value"], Rows = rows },
            });
        }

        return document;
    }
}
