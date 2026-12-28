using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Utilities;

public static class Extensions
{
    public static ChecklistTemplateModel ToModel(this DbEntity.ChecklistTemplate x) => new()
    {
        ChecklistTemplateId = x.Id, Name = x.Name, Profession = x.Profession, Specialty = x.Specialty, Version = x.Version, IsActive = x.IsActive,
        ItemCount = ChecklistRules.ItemCount(x.Content), Sections = Sections(x.Content),
    };

    private static List<ChecklistSectionModel> Sections(DbEntity.ChecklistContent? content)
        => (content?.Sections ?? []).Select(s => new ChecklistSectionModel
        {
            Title = s.Title, Items = s.Items.Select(i => new ChecklistItemModel { Key = i.Key, Text = i.Text }).ToList(),
        }).ToList();

    /// <summary>Reads <c>ChecklistTemplate</c>, so a query that maps needs <c>Include(x => x.ChecklistTemplate)</c>.</summary>
    public static ChecklistAssignmentModel ToModel(this DbEntity.ChecklistAssignment x, bool detail) => new()
    {
        ChecklistAssignmentId = x.Id, ClinicianId = x.ClinicianId, TemplateName = x.ChecklistTemplate.Name, TemplateVersion = x.ChecklistTemplate.Version, Status = x.Status,
        ItemCount = ChecklistRules.ItemCount(x.ChecklistTemplate.Content), AnsweredCount = ChecklistRules.Answered(x.ChecklistTemplate.Content, x.Answers),
        AssignedTimestamp = x.AssignedTimestamp.ToLocalDateTime(), SubmittedTimestamp = x.SubmittedTimestamp?.ToLocalDateTime(), ReviewedTimestamp = x.ReviewedTimestamp?.ToLocalDateTime(),
        ReviewNote = x.ReviewNote, CredentialId = x.CredentialId, SignatureId = x.SignatureId,
        Sections = detail ? Sections(x.ChecklistTemplate.Content) : null,
        Answers = detail ? (x.Answers?.Items ?? []).Select(a => new ChecklistAnswerModel { ItemKey = a.Key, Rating = a.Value.Rating, Frequency = a.Value.Frequency }).ToList() : null,
    };
}
