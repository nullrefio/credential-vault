using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.DataStorage.Entity;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>Writes the starting skills checklists and attestations (Part H). Adds only those whose name is not already there, so an Admin's edit is never overwritten.</summary>
public sealed class SeedChecklistTemplates : IDataMigrationStep
{
    public string Name => "20261027-seed-checklist-templates";

    public async Task Run(DataContext context)
    {
        var checklists = (await context.ChecklistTemplate.AsNoTracking().Select(x => x.Name).ToListAsync()).Select(x => x.ToLowerInvariant()).ToHashSet();
        foreach (var row in ChecklistTemplateDefaults.All.Where(x => !checklists.Contains(x.Name.ToLowerInvariant())))
            context.ChecklistTemplate.Add(ChecklistTemplate.From(row));

        var attestations = (await context.AttestationTemplate.AsNoTracking().Select(x => x.Name).ToListAsync()).Select(x => x.ToLowerInvariant()).ToHashSet();
        foreach (var row in AttestationTemplateDefaults.All.Where(x => !attestations.Contains(x.Name.ToLowerInvariant())))
            context.AttestationTemplate.Add(new AttestationTemplate { Name = row.Name, Body = row.Body, ValidityMonths = row.ValidityMonths });

        await context.SaveChangesAsync();
    }
}
