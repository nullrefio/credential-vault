using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// Writes the starting health and screening item types (Part G1). Adds only items that are not already in the table, so it never overwrites a
/// rule an Admin has changed.
/// </summary>
public sealed class SeedHealthItemTypes : IDataMigrationStep
{
    public string Name => "20261027-seed-health-item-types";

    public async Task Run(DataContext context)
    {
        var existing = (await context.HealthItemType.AsNoTracking().Select(x => new { x.CredentialType, x.SubType }).ToListAsync())
            .Select(x => (x.CredentialType, x.SubType.ToLowerInvariant()))
            .ToHashSet();

        var order = 0;
        foreach (var row in HealthItemTypeDefaults.All)
        {
            order++;
            if (existing.Contains((row.Type, row.SubType.ToLowerInvariant()))) continue;

            context.HealthItemType.Add(new DataStorage.Entity.HealthItemType
            {
                CredentialType = row.Type,
                SubType = row.SubType,
                ValidityKind = row.Kind,
                ValidityAmount = row.Amount,
                SeasonEndMonth = row.SeasonMonth,
                SeasonEndDay = row.SeasonDay,
                AllowsDeclination = row.AllowsDeclination,
                IsActive = true,
                SortOrder = order,
            });
        }

        await context.SaveChangesAsync();
    }
}
