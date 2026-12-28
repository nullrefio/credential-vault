using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// Writes the shipped message templates (Part A). Adds only the key and channel pairs that are missing, so it never overwrites
/// wording an Admin has edited. A template added later gets its own step.
/// </summary>
public sealed class SeedMessageTemplates : IDataMigrationStep
{
    public string Name => "20261027-seed-message-templates";

    public async Task Run(DataContext context)
    {
        var existing = (await context.MessageTemplate.AsNoTracking().Select(x => new { x.Key, x.Channel }).ToListAsync())
            .Select(x => (x.Key, x.Channel))
            .ToHashSet();

        foreach (var template in MessageTemplateDefaults.All)
        {
            if (existing.Contains((template.Key, template.Channel))) continue;

            context.MessageTemplate.Add(new DataStorage.Entity.MessageTemplate
            {
                Key = template.Key,
                Channel = template.Channel,
                Subject = template.Channel == Domain.Types.MessageChannelConstants.Email ? template.Subject : null,
                Body = template.Body,
                IsActive = true,
            });
        }

        await context.SaveChangesAsync();
    }
}
