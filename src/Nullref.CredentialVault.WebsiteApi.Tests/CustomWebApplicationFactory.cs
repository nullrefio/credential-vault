using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Nullref.CredentialVault.DataStorage;
using Nullref.CredentialVault.Infrastructure;
using DbEntity = Nullref.CredentialVault.DataStorage.Entity;

namespace Nullref.CredentialVault.WebsiteApi.Tests;

/// <summary>
/// Boots the real <see cref="Startup"/>/<see cref="Program"/> pipeline (routing, auth, permissions, the exception handler,
/// model validation) against an isolated in-memory <see cref="DataContext"/>, unique per factory instance. One factory per
/// test class via <c>IClassFixture</c>, so classes cannot see each other's writes.
/// </summary>
/// <remarks>
/// <para>
/// <b>Seed.</b> Deliberately small and owned by this file, not MockData: one brand, an Admin and a Viewer staff seat, and two
/// clinicians. Every account shares <see cref="SeededPassword"/>. Tests that need more create it through the API.
/// </para>
/// <para>
/// <b>Configuration.</b> <see cref="Startup"/> throws when <c>Jwt:SigningKey</c> is unset, so the factory supplies a test-only
/// key, forces an empty connection string (an empty string rather than null, so a developer's appsettings.Development.json
/// cannot point the tests at a real database), and raises the rate limits so a busy class is not rejected with 429.
/// </para>
/// <para>
/// <b>Unverified:</b> not compiled or run (no .NET SDK was available when written).
/// </para>
/// </remarks>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>Test-only signing key, long enough for HMAC-SHA256's 256-bit minimum.</summary>
    public const string TestSigningKey = "credentialvault-integration-test-signing-key-not-a-secret-0123456789";

    public const string TestIssuer = "credentialvault-tests";
    public const string TestAudience = "credentialvault-tests";

    /// <summary>The password every seeded account shares.</summary>
    public const string SeededPassword = "test-password-1";

    public const string AdminEmail = "admin@test.com";
    public const string ViewerEmail = "viewer@test.com";
    public const string ClinicianEmail = "clinician1@test.com";
    public const string OtherClinicianEmail = "clinician2@test.com";

    private readonly string _databaseName = Guid.NewGuid().ToString();

    /// <summary>Set once the host is built; the two seeded clinicians' ids.</summary>
    public Guid ClinicianId { get; private set; }

    public Guid OtherClinicianId { get; private set; }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();

        var brand = new DbEntity.Brand { Name = "Test Brand" };
        context.Brand.Add(brand);
        context.SaveChanges();

        context.StaffUser.Add(new DbEntity.StaffUser
        {
            Email = AdminEmail, DisplayName = "Test Admin", PasswordHash = PasswordHasher.Hash(SeededPassword),
            Role = StaffRoleConstants.Admin, IsActive = true,
        });
        context.StaffUser.Add(new DbEntity.StaffUser
        {
            Email = ViewerEmail, DisplayName = "Test Viewer", PasswordHash = PasswordHasher.Hash(SeededPassword),
            Role = StaffRoleConstants.Viewer, IsActive = true,
        });

        var first = NewClinician(brand.Id, ClinicianEmail, "One");
        var second = NewClinician(brand.Id, OtherClinicianEmail, "Two");
        context.Clinician.AddRange(first, second);
        context.SaveChanges();

        ClinicianId = first.Id;
        OtherClinicianId = second.Id;
        return host;
    }

    private static DbEntity.Clinician NewClinician(Guid brandId, string email, string lastName) => new()
    {
        FirstName = "Test", LastName = lastName, Profession = "Physician", Email = email, BrandId = brandId,
        PasswordHash = PasswordHasher.Hash(SeededPassword), IsActive = true,
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Swagger is only wired up in Development, and ApiSpecTest reads it.
        builder.UseEnvironment("Development");

        // Startup reads these while the services are registered, before ConfigureAppConfiguration callbacks apply.
        builder.UseSetting("RateLimiting:PermitLimit", "100000");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100000");
        builder.UseSetting("RateLimiting:TokenPermitLimit", "100000");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "",
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:ExpirationDays"] = "1",
                ["NpiData:BaseUrl"] = "",
                ["Monitoring:Enabled"] = "false",
                ["RateLimiting:PermitLimit"] = "100000",
                ["RateLimiting:AuthPermitLimit"] = "100000",
                ["RateLimiting:TokenPermitLimit"] = "100000",
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // Startup's AddDbContext registers an IDbContextOptionsConfiguration<DataContext> lambda as well as the options;
            // both go, so the in-memory provider below is the only one.
            services.RemoveAll<IDbContextOptionsConfiguration<DataContext>>();
            services.RemoveAll<DbContextOptions<DataContext>>();
            services.AddDbContext<DataContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }
}
