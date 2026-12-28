using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Nullref.EFCore.Extensions;
using Nullref.CredentialVault.Infrastructure.ConfigurationProviders;
using Serilog;

namespace Nullref.CredentialVault.DataStorage.Migrations;

/// <summary>
/// The migration runner. Applies every pending migration to the configured database and exits —
/// this is what the deploy pipeline runs before starting the API, and what a developer runs after
/// pulling a new migration. The API itself never migrates (standards.md §6).
/// </summary>
/// <remarks>
/// Order, each step idempotent: <c>Database.Migrate()</c>, then the C# data migrations in <c>Manual/</c> that have not run yet. Configuration follows <c>StandardConfig</c>, so
/// <c>ConnectionStrings__Default</c> from the deploy compose file wins over any local file.
/// </remarks>
public class Program
{
    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

        try
        {
            var configuration = new ConfigurationBuilder().StandardConfig(args).Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext()
                .CreateLogger();

            var connectionString = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Log.Fatal(
                    "No ConnectionStrings:Default value found. Set it in appsettings.development.json " +
                    "or as the ConnectionStrings__Default environment variable.");
                return 1;
            }

            var options = new DbContextOptionsBuilder<DataMigrationContext>()
                .UseCredentialVaultNpgsql(connectionString)
                .Options;

            using (var context = new DataMigrationContext(new ContextStartup(null), options))
            {
                Log.Information("Applying migrations (history table {HistoryTable})...", DataMigrationContext.HistoryTable);
                await context.Database.MigrateAsync();
                Log.Information("Migrations applied");

                // With an encryption key configured, files stored in the clear are encrypted too.
                var steps = Manual.DataMigrationRunner.Steps.ToList();
                var encryption = configuration.GetSection("Documents").Get<Nullref.CredentialVault.Infrastructure.DocumentEncryptionSettings>() ?? new();
                if (!string.IsNullOrWhiteSpace(encryption.EncryptionKey))
                {
                    var disk = new Nullref.CredentialVault.Infrastructure.DiskDocumentStore(
                        configuration.GetSection("DocumentStore").Get<Nullref.CredentialVault.Infrastructure.DocumentStoreSettings>() ?? new());
                    steps.Add(new Manual.EncryptExistingDocuments(new Nullref.CredentialVault.Infrastructure.EncryptedDocumentStore(disk, encryption)));
                }

                var ran = await Manual.DataMigrationRunner.Run(context, steps);
                Log.Information("{Count} data migration(s) run", ran);
            }

            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Migration runner failed");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
