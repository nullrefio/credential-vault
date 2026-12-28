using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// Writes the Nurse Licensure Compact member list (Part F3). Adds only states that are not already in the table, so it never overwrites a
/// correction an Admin has made.
/// </summary>
public sealed class SeedCompactJurisdictions : IDataMigrationStep
{
    public string Name => "20261027-seed-compact-jurisdictions";

    public async Task Run(DataContext context)
    {
        var existing = (await context.CompactJurisdiction.AsNoTracking().Where(x => x.Compact == "NLC").Select(x => x.StateCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var row in CompactJurisdictionDefaults.All)
        {
            if (existing.Contains(row.StateCode)) continue;

            context.CompactJurisdiction.Add(new DataStorage.Entity.CompactJurisdiction
            {
                StateCode = row.StateCode,
                Compact = "NLC",
                IsMember = true,
                ImplementationStatus = row.Implemented ? CompactImplementationConstants.Implemented : CompactImplementationConstants.NotYetImplemented,
                EffectiveDate = row.Effective,
                VerifiedOn = CompactJurisdictionDefaults.VerifiedOn,
            });
        }

        await context.SaveChangesAsync();
    }
}
