using Nullref.EFCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nullref.CredentialVault.DataStorage;
using Nullref.CredentialVault.Infrastructure.ConfigurationProviders;
using Serilog;

namespace Nullref.CredentialVault.MockData.TestHarness;

/// <summary>Runs <see cref="MockDataSeeder"/> against a real PostgreSQL database.</summary>
/// <remarks>
/// <para>
/// <b>This is destructive.</b> With <c>MockData:PurgeData</c> true (the default) it deletes every clinician, credential,
/// verification, exclusion check, alert, reference, packet, staff seat and brand in the target database before rebuilding
/// them. Check which database <c>ConnectionStrings:Default</c> points at before running it.
/// </para>
/// <para>
/// It always targets PostgreSQL: there is no in-memory fallback, because a seeder that silently filled a throwaway database
/// instead of the one you meant would be worse than useless. No connection string means exit code 1. The schema must already
/// exist (apply the migrations first).
/// </para>
/// <para>
/// Configuration is <c>StandardConfig</c>: <c>appsettings.json</c>, then <c>appsettings.development.json</c> in Debug builds,
/// then the command line, then environment variables, so a deploy can point this at a different database without editing
/// anything.
/// </para>
/// </remarks>
public class Program
{
    public static int Main(string[] args)
    {
        var configuration = new ConfigurationBuilder().StandardConfig(args).Build();

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .CreateLogger();

        try
        {
            var connectionString = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Log.Fatal(
                    "No ConnectionStrings:Default value found. Set it in appsettings.json, in appsettings.development.json, " +
                    "or as the ConnectionStrings__Default environment variable.");
                return 1;
            }

            var purgeData = configuration.GetValue("MockData:PurgeData", true);

            var options = new DbContextOptionsBuilder<DataContext>()
                .UseCredentialVaultNpgsql(connectionString)
                .Options;

            using var context = new DataContext(new ContextStartup(null), options);
            using var loggerFactory = LoggerFactory.Create(builder => builder.AddSerilog());
            var logger = loggerFactory.CreateLogger<Program>();

            Log.Information("Seeding PostgreSQL (purgeData: {PurgeData})...", purgeData);

            var started = DateTime.UtcNow;
            var result = MockDataSeeder.Seed(context, purgeData, logger: logger);
            var elapsed = DateTime.UtcNow - started;

            if (result.Skipped)
            {
                Log.Warning("Nothing seeded: the database already holds data. Set MockData:PurgeData to true to replace it.");
                return 2;
            }

            Log.Information(
                "Seed complete in {Seconds:F1}s: {Brands} brands, {Staff} staff seats, {Clinicians} clinicians, {Credentials} credentials, " +
                "{Verifications} verifications, {Exclusions} exclusion checks, {Alerts} alerts, {References} reference requests, {Packets} packets, {Facilities} facilities, {Assignments} assignments, {Messages} messages, {Snapshots} metric snapshots.",
                elapsed.TotalSeconds, result.Brands, result.StaffUsers, result.Clinicians, result.Credentials,
                result.Verifications, result.ExclusionChecks, result.Alerts, result.ReferenceRequests, result.Packets,
                result.Facilities, result.Assignments, result.Messages, result.Snapshots);

            Log.Information("Staff logins (password {Password}): {Admin}, {Credentialer}, {Recruiter}, {Viewer}",
                MockDataSeeder.MockPassword, MockDataSeeder.AdminEmail, MockDataSeeder.CredentialerEmail, MockDataSeeder.RecruiterEmail, MockDataSeeder.ViewerEmail);
            Log.Information("Clinician logins (same password): {First} ... {Last}",
                MockDataSeeder.ClinicianEmail(1), MockDataSeeder.ClinicianEmail(MockDataSeeder.ClinicianCount));

            foreach (var link in result.Links)
                Log.Information("Demo link: {Description}: {Path}", link.Description, link.Path);

            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Seeding failed");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
