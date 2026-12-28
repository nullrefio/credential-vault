using System.Text;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Utilities;

/// <summary>Pure rules for skills checklists: what is signed, how far along an assignment is, and how a proficiency reads.</summary>
public static class ChecklistRules
{
    public static readonly string[] RatingLabels = ["", "No experience", "Limited", "Competent", "Proficient"];

    public static int ItemCount(DbEntity.ChecklistContent? content) => content?.Sections.Sum(s => s.Items.Count) ?? 0;

    /// <summary>How many items have an answer (an answer to a key that is no longer in the checklist does not count).</summary>
    public static int Answered(DbEntity.ChecklistContent? content, DbEntity.ChecklistAnswers? answers)
    {
        if (content is null || answers is null) return 0;
        var keys = content.Sections.SelectMany(s => s.Items).Select(i => i.Key).ToHashSet();
        return answers.Items.Count(a => keys.Contains(a.Key) && a.Value.Rating is >= 1 and <= 4);
    }

    /// <summary>
    /// The exact text a signature covers: the checklist name and version, every skill with the rating and frequency given. Hashing it means the
    /// record proves what the clinician saw and answered, not only that they signed something.
    /// </summary>
    public static string SignedContent(string name, int version, DbEntity.ChecklistContent content, DbEntity.ChecklistAnswers answers)
    {
        var text = new StringBuilder();
        text.Append(name).Append(" v").Append(version).Append('\n');
        foreach (var section in content.Sections)
        {
            text.Append("## ").Append(section.Title).Append('\n');
            foreach (var item in section.Items)
            {
                answers.Items.TryGetValue(item.Key, out var answer);
                text.Append(item.Key).Append('|').Append(item.Text).Append('|').Append(answer?.Rating ?? 0).Append('|').Append(answer?.Frequency ?? string.Empty).Append('\n');
            }
        }

        return text.ToString();
    }

    /// <summary>Average proficiency per section, as "ICU: 3.4 of 4 across 7 skills".</summary>
    public static IReadOnlyList<string> SectionSummary(DbEntity.ChecklistContent content, DbEntity.ChecklistAnswers answers)
        => content.Sections
            .Select(section =>
            {
                var ratings = section.Items.Where(i => answers.Items.ContainsKey(i.Key)).Select(i => answers.Items[i.Key].Rating).ToList();
                return ratings.Count == 0
                    ? $"{section.Title}: no answers"
                    : $"{section.Title}: {ratings.Average():0.0} of 4 across {ratings.Count} skill{(ratings.Count == 1 ? string.Empty : "s")}";
            })
            .ToList();

    /// <summary>The signed checklist as a document: every skill with its rating, then the signature block.</summary>
    public static ReportDocument ToDocument(string clinicianName, string name, int version, DbEntity.ChecklistContent content, DbEntity.ChecklistAnswers answers, DbEntity.Signature? signature)
    {
        var document = new ReportDocument { Title = name, Subtitle = $"Skills checklist for {clinicianName} (version {version})" };
        var summary = new ReportSection { Heading = "Summary" };
        summary.Paragraphs.AddRange(SectionSummary(content, answers));
        summary.Paragraphs.Add("Ratings: 1 no experience, 2 limited, 3 competent, 4 proficient. These are the clinician's own ratings.");
        document.Sections.Add(summary);

        foreach (var section in content.Sections)
        {
            document.Sections.Add(new ReportSection
            {
                Heading = section.Title,
                Table = new ReportTable
                {
                    Headers = ["Skill", "Rating", "How often"],
                    Rows = section.Items.Select(i =>
                    {
                        answers.Items.TryGetValue(i.Key, out var a);
                        return new List<string> { i.Text, a is null ? "—" : $"{a.Rating} ({RatingLabels[Math.Clamp(a.Rating, 1, 4)]})", a?.Frequency ?? "—" };
                    }).ToList(),
                },
            });
        }

        document.Sections.Add(SignatureBlock(signature));
        return document;
    }

    /// <summary>Who signed, when, from where and the hash of what they signed. Shown at the end of a signed document and in a packet.</summary>
    public static ReportSection SignatureBlock(DbEntity.Signature? signature)
    {
        var block = new ReportSection { Heading = "Signature" };
        if (signature is null)
        {
            block.Paragraphs.Add("Not signed.");
            return block;
        }

        block.Table = new ReportTable
        {
            Headers = ["Field", "Value"],
            Rows =
            [
                new() { "Signed by", signature.TypedName },
                new() { "Signed at (UTC)", signature.SignedTimestamp.ToString("yyyy-MM-dd HH:mm") },
                new() { "Agreed to", signature.ConsentText },
                new() { "From address", signature.IpAddress ?? "—" },
                new() { "Content hash (SHA-256)", signature.ContentSha256 },
            ],
        };
        return block;
    }
}
