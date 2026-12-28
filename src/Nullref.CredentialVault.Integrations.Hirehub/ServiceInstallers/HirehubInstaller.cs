using Nullref.CredentialVault.Integrations.Hirehub.Services;

namespace Nullref.CredentialVault.Integrations.Hirehub.ServiceInstallers;

public static class HirehubInstaller
{
    /// <summary>
    /// Binds the <c>Hirehub</c> section to <see cref="HirehubSettings"/> and registers the generated
    /// <see cref="IHireHubIntegrationClient"/> behind <c>IHttpClientFactory</c>. The integration is off until
    /// <c>Hirehub:Enabled</c> is true and a token is set, so a host without one still starts. The clinician and credential
    /// summary services are found by the host's lifetime scan once it includes this assembly.
    /// </summary>
    public static IServiceCollection AddHirehubIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("Hirehub").Get<HirehubSettings>() ?? new HirehubSettings();
        services.AddSingleton(settings);

        services.AddHttpClient(HirehubClientFactory.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(60));
        services.AddSingleton<IHirehubClientFactory, HirehubClientFactory>();
        services.AddScoped(sp => sp.GetRequiredService<IHirehubClientFactory>().Create());
        return services;
    }
}
