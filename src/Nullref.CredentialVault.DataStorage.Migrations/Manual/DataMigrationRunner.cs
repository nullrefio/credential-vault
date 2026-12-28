using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// One C# data migration (standards section 6, step 5): work on rows that SQL cannot do cleanly (seeding text, re-encrypting
/// files). Each runs once; the runner records its <see cref="Name"/> in <c>data_migration</c>. Write them to be safe to repeat
/// anyway, because a run that stops half way is repeated from the start.
/// </summary>
public interface IDataMigrationStep
{
    /// <summary>Unique and permanent. Never rename an applied step: a new name runs it again.</summary>
    string Name { get; }

    Task Run(DataContext context);
}

public static class DataMigrationRunner
{
    /// <summary>Every step, in the order they run. Append only.</summary>
    internal static readonly IReadOnlyList<IDataMigrationStep> Steps =
    [
        new SeedMessageTemplates(),
        new SeedRequirementSets(),
        new SeedCompactJurisdictions(),
        new SeedHealthItemTypes(),
        new SeedChecklistTemplates(),
        new BackfillDemoAndHistory(),
    ];

    /// <summary>Runs the steps that have not run yet, in order, recording each after it succeeds. Returns how many ran.</summary>
    public static async Task<int> Run(DataContext context, IEnumerable<IDataMigrationStep>? steps = null)
    {
        var applied = (await context.DataMigration.AsNoTracking().Select(x => x.Name).ToListAsync()).ToHashSet();
        var ran = 0;

        foreach (var step in steps ?? Steps)
        {
            if (applied.Contains(step.Name)) continue;

            Log.Information("Running data migration {Name}...", step.Name);
            await step.Run(context);

            context.DataMigration.Add(new DataStorage.Entity.DataMigration { Name = step.Name, AppliedTimestamp = DateTime.UtcNow });
            await context.SaveChangesAsync();
            ran++;
        }

        return ran;
    }
}
