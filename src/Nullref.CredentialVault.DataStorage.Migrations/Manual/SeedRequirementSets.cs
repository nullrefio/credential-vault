using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// Writes the agency's library of requirement sets (Part B). Adds only sets whose name is not already in the library, so it never
/// overwrites a set an Admin has edited.
/// </summary>
public sealed class SeedRequirementSets : IDataMigrationStep
{
    public string Name => "20261027-seed-requirement-sets";

    public async Task Run(DataContext context)
    {
        var existing = (await context.RequirementSet.AsNoTracking()
                .Where(x => x.FacilityId == null)
                .Select(x => x.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var set in RequirementSetDefaults.All)
        {
            if (existing.Contains(set.Name)) continue;

            var entity = new DataStorage.Entity.RequirementSet { Name = set.Name, Profession = set.Profession, Unit = set.Unit, IsActive = true };
            var order = 0;
            foreach (var item in set.Items)
            {
                entity.RequirementItemList.Add(new DataStorage.Entity.RequirementItem
                {
                    RequirementSetId = entity.Id,
                    CredentialType = item.Type,
                    SubType = item.SubType,
                    MustBeVerified = item.MustBeVerified,
                    MustBeValidThroughAssignmentEnd = item.ThroughEnd,
                    AcceptsCompactLicense = item.Compact,
                    IsOptional = item.Optional,
                    Notes = item.Notes,
                    SortOrder = order++,
                });
            }

            context.RequirementSet.Add(entity);
        }

        await context.SaveChangesAsync();
    }
}
