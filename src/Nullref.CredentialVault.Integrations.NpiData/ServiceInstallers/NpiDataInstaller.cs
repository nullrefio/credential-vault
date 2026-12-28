namespace Nullref.CredentialVault.Integrations.NpiData.ServiceInstallers;

public class NpiDataSettings
{
    /// <summary>Host only, e.g. https://npi.example.com. Empty means the null gateway is used.</summary>
    public string BaseUrl { get; set; } = string.Empty;
}

public static class NpiDataInstaller
{
    /// <summary>
    /// Registers the real gateway when <c>NpiData:BaseUrl</c> is set, otherwise the null gateway so a host
    /// without NpiData still starts (every look-up then reports "not found").
    /// </summary>
    public static IServiceCollection AddNpiDataIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("NpiData").Get<NpiDataSettings>() ?? new NpiDataSettings();
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
        {
            services.AddSingleton<Services.INpiDataGateway, Services.NullNpiDataGateway>();
            return services;
        }

        services.AddNpiDataClient(o => o.BaseUrl = settings.BaseUrl);
        services.AddScoped<Services.INpiDataGateway, Services.NpiDataGateway>();
        return services;
    }
}
