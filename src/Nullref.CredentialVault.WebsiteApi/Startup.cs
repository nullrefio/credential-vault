using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;
using Nullref.Common.Caching;
using Nullref.Common.DependencyInjection;
using Nullref.CredentialVault.Infrastructure;
using Nullref.CredentialVault.Integrations.Hirehub.ServiceInstallers;
using Nullref.CredentialVault.Integrations.Hirehub.Services;
using Nullref.CredentialVault.Infrastructure.Reports;
using Nullref.CredentialVault.Integrations.Messaging.ServiceInstallers;
using Nullref.CredentialVault.Integrations.Messaging.Services;
using Nullref.CredentialVault.Integrations.NpiData.ServiceInstallers;
using Nullref.EFCore.Extensions;
using Nullref.CredentialVault.WebsiteApi.Controllers;
using Nullref.CredentialVault.WebsiteApi.Exceptions;
using Nullref.CredentialVault.WebsiteApi.Middleware;
using Nullref.CredentialVault.DataStorage.Services.Core;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;
using Serilog;

[assembly: ApiConventionType(typeof(DefaultApiResponses))]

namespace Nullref.CredentialVault.WebsiteApi;

public sealed class Startup
{
    private readonly IWebHostEnvironment _environment;

    public Startup(IConfiguration configuration, IWebHostEnvironment environment)
    {
        Configuration = configuration;
        _environment = environment;
    }

    private IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        // Behind the shared nginx the TCP peer is the proxy, so the rate limiter and the packet access log would see one
        // address for everybody. Trust X-Forwarded-* only from the configured networks (default: the private ranges Docker
        // networks come from). Never trust it from anywhere, or a caller could spoof its address.
        // Keys for other systems that read standing server to server. Empty by default, which keeps those endpoints shut.
        services.AddSingleton(Configuration.GetSection("PartnerApi").Get<PartnerApiSettings>() ?? new PartnerApiSettings());

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            var networks = Configuration.GetSection("ForwardedHeaders:TrustedNetworks").Get<string[]>()
                           ?? ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "::1/128"];
            foreach (var network in networks)
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

        services.AddControllers()
            .AddJsonOptions(x =>
            {
                // Enums travel as names, not integers: the number is contractual in the database, the name is the API contract.
                x.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                x.JsonSerializerOptions.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
            });

        // Only the configured website origins. Unlike a public job board this API holds credential data, so there is no
        // "allow any origin" fallback: an empty list means no cross-origin browser access at all.
        var origins = Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddDefaultPolicy(policy =>
        {
            if (origins.Length > 0)
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
        }));

        // PostgreSQL when a connection string is set, otherwise an empty in-memory database so the API boots without one.
        // Startup neither migrates nor seeds: schema comes from the migration runner, data from MockData.TestHarness.
        services.AddScoped<IContextStartup>(_ => new ContextStartup(null));
        var connectionString = Configuration.GetConnectionString("Default");
        services.AddDbContext<DataContext>((sp, options) =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
                options.UseCredentialVaultNpgsql(connectionString);
            else
                options.UseInMemoryDatabase("credentialvault");
        });

        services.AddScoped<ICacheProvider, MemoryCacheProvider>();
        services.AddSingleton<IDateService, DateService>();

        // One caller context per request under both of its shapes (the middleware writes the id on the instance every
        // service in that request reads it from).
        services.AddScoped<UserContextModel>();
        services.AddScoped<IUserContextService>(sp => sp.GetRequiredService<UserContextModel>());

        var jwtSettings = Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
        if (string.IsNullOrWhiteSpace(jwtSettings.SigningKey))
            throw new InvalidOperationException("Jwt:SigningKey is not configured. The API refuses to start rather than sign tokens with an empty key.");
        if (string.IsNullOrWhiteSpace(jwtSettings.Audience))
            throw new InvalidOperationException("Jwt:Audience is not configured. With ValidateAudience on, an empty audience 401s every authenticated request.");
        services.AddSingleton(jwtSettings);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
            });
        services.AddAuthorization();

        // Uploaded files: bytes on disk behind IDocumentStore, never in PostgreSQL.
        services.AddSingleton(Configuration.GetSection("DocumentStore").Get<DocumentStoreSettings>() ?? new DocumentStoreSettings());
        services.AddSingleton(Configuration.GetSection("Documents").Get<DocumentEncryptionSettings>() ?? new DocumentEncryptionSettings());
        // Encrypted at rest (AES-GCM, a key per file wrapped by Documents:EncryptionKey); an empty key passes bytes through, for a developer machine.
        services.AddSingleton<EncryptedDocumentStore>(sp => new EncryptedDocumentStore(new DiskDocumentStore(sp.GetRequiredService<DocumentStoreSettings>()), sp.GetRequiredService<DocumentEncryptionSettings>()));
        services.AddSingleton<IDocumentStore>(sp => sp.GetRequiredService<EncryptedDocumentStore>());

        services.AddHttpClient();
        services.AddNpiDataIntegration(Configuration);
        services.AddHirehubIntegration(Configuration);
        services.AddMessagingIntegration(Configuration);

        // PDF reports: the renderer holds no state, so one instance serves every request.
        services.AddSingleton(Configuration.GetSection("Nursys").Get<NursysSettings>() ?? new NursysSettings());
        services.AddSingleton(Configuration.GetSection("Screening").Get<ScreeningSettings>() ?? new ScreeningSettings());
        services.AddSingleton(Configuration.GetSection("DocumentReading").Get<DocumentReadingSettings>() ?? new DocumentReadingSettings());
        services.AddSingleton(Configuration.GetSection("Integrations").Get<IntegrationsSettings>() ?? new IntegrationsSettings());
        services.AddSingleton(Configuration.GetSection("Reports").Get<ReportSettings>() ?? new ReportSettings());
        services.AddSingleton<IPdfRenderer, QuestPdfRenderer>();

        // The monitoring sweeps, off unless Monitoring:Enabled is true (read on every tick).
        services.AddHostedService<MonitoringWorker>();

        services.InstallServicesAllAssemblies(Configuration, Assembly.GetExecutingAssembly()
            .ToAssemblies()
            .Include<ClinicianService>()
            .Include<CredentialSummaryService>()
            .Include<EmailSender>());

        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services.AlertService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services.ExclusionCheckService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services.VerificationService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services.PacketService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Services.ReferenceService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Services.ClinicianService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Services.StaffService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Services.StandingService>();
        services.AddScoped<Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services.CredentialService>();
    }

    public void Configure(WebApplication app)
    {
        // First, so every later middleware (logging, rate limiter, HTTPS rules) sees the real client address and scheme.
        app.UseForwardedHeaders();

        // Request logging leaves the path out on purpose: the packet and referee links carry their secret token in the
        // path, and a log line with the path would be a log of live credentials.
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {Endpoint} responded {StatusCode} in {Elapsed:0.0000} ms";
            options.EnrichDiagnosticContext = (diagnostic, http) => diagnostic.Set("Endpoint", http.GetEndpoint()?.DisplayName ?? "unmatched");
        });

        app.UseSecurityHeaders();

        // UseDeveloperExceptionPage before ConfigureExceptionHandler, or it would swallow ForbiddenException and friends
        // into a generic 500 before the handler sees them.
        // The API documentation is public in every environment (it describes routes and shapes, not data); every route it lists
        // still requires its own sign-in, API key or packet token.
        app.UseSwagger(c => c.RouteTemplate = "api/swagger/{documentName}/swagger.json");
        app.UseSwaggerUI(c =>
        {
            c.RoutePrefix = "api/swagger";
            c.SwaggerEndpoint("v1/swagger.json", "Credential Vault API");
        });

        if (_environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseHsts();
        }

        app.ConfigureExceptionHandler();
        app.UseCors();
        app.UseRateLimiter();
        app.UseAuthentication();

        // After UseAuthentication (or HttpContext.User has no claims yet), before UseAuthorization.
        app.UseUserContext();

        app.UseAuthorization();
        app.MapControllers();
    }
}
