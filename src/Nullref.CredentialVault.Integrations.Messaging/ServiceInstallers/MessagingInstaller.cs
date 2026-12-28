using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Nullref.CredentialVault.Integrations.Messaging.ServiceInstallers;

public static class MessagingInstaller
{
    /// <summary>
    /// Binds the <c>Messaging</c>, <c>Simulation</c> and <c>Deploy</c> sections to their settings classes and registers them as
    /// singletons. The senders themselves are found by the host's lifetime scan once it includes this assembly. Throws, so the
    /// host does not start, when a simulation flag is on in a deployment that is not a demo (<see cref="SimulationGuard"/>).
    /// </summary>
    public static IServiceCollection AddMessagingIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var simulation = configuration.GetSection("Simulation").Get<SimulationSettings>() ?? new SimulationSettings();
        var deploy = configuration.GetSection("Deploy").Get<DeploySettings>() ?? new DeploySettings();
        SimulationGuard.EnsureAllowed(simulation, deploy);

        services.AddSingleton(simulation);
        services.AddSingleton(deploy);
        services.AddSingleton(configuration.GetSection("Messaging").Get<MessagingSettings>() ?? new MessagingSettings());
        return services;
    }
}
