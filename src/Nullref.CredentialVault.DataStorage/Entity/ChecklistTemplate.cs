namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A skills checklist for a profession and specialty. Immutable once assigned: an edit writes a new row with the next version, so an
/// assignment always shows the questions the clinician actually answered.
/// </summary>
public class ChecklistTemplate : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 150;
        public const int Profession = 100;
        public const int Specialty = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed, MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Profession)]
    public string Profession { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Specialty)]
    public string? Specialty { get; set; }

    [Required]
    public int Version { get; set; } = 1;

    [Required, Indexed]
    public bool IsActive { get; set; } = true;

    /// <summary>jsonb, see <see cref="ChecklistContent"/>.</summary>
    public ChecklistContent? Content { get; set; }

    /// <summary>A template row from the starting content: item keys are <c>s{section}i{item}</c>.</summary>
    public static ChecklistTemplate From(Nullref.CredentialVault.Infrastructure.ChecklistTemplateDefaults.Template row)
    {
        var content = new ChecklistContent();
        for (var s = 0; s < row.Sections.Count; s++)
        {
            var section = new ChecklistSection { Title = row.Sections[s].Title };
            for (var i = 0; i < row.Sections[s].Items.Count; i++)
                section.Items.Add(new ChecklistItem { Key = $"s{s + 1}i{i + 1}", Text = row.Sections[s].Items[i] });
            content.Sections.Add(section);
        }

        return new ChecklistTemplate { Name = row.Name, Profession = row.Profession, Specialty = row.Specialty, Content = content };
    }
}

/// <summary>The sections and items of a checklist. Stored as jsonb on <see cref="ChecklistTemplate"/>.</summary>
[ModelIgnore]
public class ChecklistContent
{
    public List<ChecklistSection> Sections { get; set; } = [];
}

[ModelIgnore]
public class ChecklistSection
{
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    public List<ChecklistItem> Items { get; set; } = [];
}

[ModelIgnore]
public class ChecklistItem
{
    /// <summary>Stable within the template; answers are keyed by it.</summary>
    [MaxLength(40)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Text { get; set; } = string.Empty;
}
