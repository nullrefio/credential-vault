using Microsoft.Extensions.DependencyInjection;
using Nullref.Common.ModelBases;
using Nullref.CredentialVault.DataStorage.Services.Core;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;
using Nullref.CredentialVault.Integrations.NpiData.Services;

namespace Nullref.CredentialVault.WebsiteApi.Tests;

/// <summary>
/// Composition-root checks: every service a controller asks for can actually be built. Registration is by attribute
/// (<c>[ScopedLifetime]</c> discovered by <c>InstallServicesAllAssemblies</c>), so a missing attribute is not a compile error;
/// it is a runtime failure on the first request that touches the service. Resolving each one here makes it a red build.
/// </summary>
public class ServiceInstallerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ServiceInstallerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // Concrete classes are listed where controllers' generated handlers inject the class itself (see Services.Core AGENTS.md).
    public static TheoryData<Type> RegisteredServices =>
    [
        typeof(IServiceConfiguration),
        typeof(IPermissionService),
        typeof(IBrandService),
        typeof(IAuthService),
        typeof(IMonitoringSweeps),
        typeof(INpiDataGateway),
        typeof(Nullref.CredentialVault.Integrations.Licensing.Nursys.INursysGateway),
        typeof(Nullref.CredentialVault.Integrations.Vms.Services.IVmsConnector),
        typeof(Nullref.CredentialVault.Integrations.Hirehub.Services.IHirehubStandingClient),
        typeof(Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Services.IIntegrationService),
        typeof(Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Services.IPartnerKeyService),
        typeof(Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Services.IVmsService),
        typeof(AlertService),
        typeof(ExclusionCheckService),
        typeof(VerificationService),
        typeof(PacketService),
        typeof(ReferenceService),
        typeof(ClinicianService),
        typeof(CredentialService),
    ];

    [Theory]
    [MemberData(nameof(RegisteredServices))]
    public void EveryServiceResolves(Type serviceType)
    {
        using var scope = _factory.Services.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetService(serviceType));
    }

    /// <summary>Two registrations of the caller context would hand the middleware one instance and every service another.</summary>
    [Fact]
    public void TheUserContextIsOneInstancePerScope_UnderBothShapes()
    {
        using var scope = _factory.Services.CreateScope();
        var concrete = scope.ServiceProvider.GetRequiredService<UserContextModel>();
        var byInterface = scope.ServiceProvider.GetRequiredService<IUserContextService>();
        Assert.Same(concrete, byInterface);
    }

    [Fact]
    public void EachScopeGetsItsOwnUserContext()
    {
        using var first = _factory.Services.CreateScope();
        using var second = _factory.Services.CreateScope();
        Assert.NotSame(
            first.ServiceProvider.GetRequiredService<IUserContextService>(),
            second.ServiceProvider.GetRequiredService<IUserContextService>());
    }

    /// <summary>With no NpiData:BaseUrl the null gateway is the one in use, so the tests and a fresh checkout never call out.</summary>
    [Fact]
    public void WithNoNpiDataUrl_TheNullGatewayIsRegistered()
    {
        using var scope = _factory.Services.CreateScope();
        Assert.IsType<NullNpiDataGateway>(scope.ServiceProvider.GetRequiredService<INpiDataGateway>());
    }
}
