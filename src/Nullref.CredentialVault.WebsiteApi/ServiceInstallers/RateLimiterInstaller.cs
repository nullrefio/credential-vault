using System.Reflection;
using System.Threading.RateLimiting;
using Nullref.Common.DependencyInjection;

namespace Nullref.CredentialVault.WebsiteApi.ServiceInstallers;

/// <summary>
/// A global fixed-window limiter per client address, plus two named policies for the anonymous endpoints. The packet and
/// referee links are secrets guarded only by a 256-bit token, so the limit exists to make guessing pointless and to stop a
/// scraper hammering them; sign-in and password reset get the tighter one.
/// </summary>
public class RateLimiterInstaller : IServiceInstaller
{
    /// <summary>Sign-in and password reset.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Anonymous token links: the packet view and the referee form.</summary>
    public const string TokenPolicy = "token";

    /// <summary>Partner systems calling with an API key; a machine polls more than a person opens a link.</summary>
    public const string PartnerPolicy = "partner";

    public void InstallServices(IServiceCollection services, IConfiguration configuration, Dictionary<string, string> bag, params Assembly[] assemblies)
        => InstallServices(services, configuration, assemblies);

    public void InstallServices(IServiceCollection services, IConfiguration configuration, params Assembly[] assemblies)
    {
        var settings = configuration.GetSection("RateLimiting").Get<RateLimiterSettings>() ?? new RateLimiterSettings();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: Client(httpContext),
                    factory: _ => Window(settings.PermitLimit, settings.WindowSeconds, settings.QueueLimit)));

            options.AddPolicy(AuthPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(Client(httpContext), _ => Window(settings.AuthPermitLimit, settings.WindowSeconds, 0)));

            options.AddPolicy(TokenPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(Client(httpContext), _ => Window(settings.TokenPermitLimit, settings.WindowSeconds, 0)));

            options.AddPolicy(PartnerPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(Client(httpContext), _ => Window(settings.PartnerPermitLimit, settings.WindowSeconds, 0)));
        });
    }

    private static string Client(HttpContext httpContext) => httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static FixedWindowRateLimiterOptions Window(int permits, int seconds, int queue) => new()
    {
        PermitLimit = permits,
        Window = TimeSpan.FromSeconds(seconds),
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        QueueLimit = queue,
    };
}

public class RateLimiterSettings
{
    public int PermitLimit { get; set; } = 100;
    public int AuthPermitLimit { get; set; } = 10;
    public int TokenPermitLimit { get; set; } = 20;
    public int PartnerPermitLimit { get; set; } = 300;
    public int WindowSeconds { get; set; } = 60;
    public int QueueLimit { get; set; } = 0;
}
