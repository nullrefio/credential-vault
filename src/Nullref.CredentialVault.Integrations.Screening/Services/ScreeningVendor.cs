namespace Nullref.CredentialVault.Integrations.Screening.Services;

/// <summary>
/// A background check and drug screen vendor. Never throws; every outcome is a value (standards section 8 seams). Orders carry an FCRA
/// authorization the caller has already recorded; the vendor runs its own disclosure flow when it invites the clinician.
/// </summary>
public interface IScreeningVendor
{
    /// <summary>The vendor's name, written on the order.</summary>
    string Name(bool isDemo);

    /// <summary>Whether an order for this clinician would be taken by a working source (the simulated one only for demo clinicians).</summary>
    bool Available(bool isDemo);

    Task<VendorOrder> Order(ScreeningOrderRequest request);

    /// <summary>The order's status, or null when the vendor cannot say right now (the caller leaves it as it was and asks again).</summary>
    Task<VendorStatus?> GetStatus(VendorStatusRequest request);

    Task<bool> Cancel(string reference, bool isDemo);
}

/// <summary>The real adapter: Checkr first (Sterling or First Advantage are alternatives behind the same interface).</summary>
[NoLifetime]
public sealed class CheckrScreeningVendor : IScreeningVendor
{
    private readonly ScreeningSettings _settings;
    private readonly ILogger _logger;

    public CheckrScreeningVendor(ScreeningSettings settings, ILogger logger)
    {
        _settings = settings.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public string Name(bool isDemo) => "Checkr";

    public bool Available(bool isDemo) => false;

    public Task<VendorOrder> Order(ScreeningOrderRequest request)
    {
        // TODO(sim): needs a Checkr (or Sterling / First Advantage) account, API key, packages per kind, and a webhook endpoint; the FCRA disclosure and authorization flow comes from the vendor's invitation.
        _logger.LogWarning("The screening vendor is not built; a {Kind} order was not placed.", request.Kind);
        return Task.FromResult(VendorOrder.No(_settings.IsConfigured ? "The screening vendor is not built yet." : "Screening is not configured."));
    }

    public Task<VendorStatus?> GetStatus(VendorStatusRequest request) => Task.FromResult<VendorStatus?>(null);

    public Task<bool> Cancel(string reference, bool isDemo) => Task.FromResult(false);
}

/// <summary>
/// Behaves like a screening vendor on invented data. An order is Ordered for 10 seconds, Invited until 25, In progress until 55 and then Complete with an
/// outcome of Clear, except for the one seeded clinician whose last name is <see cref="ConsiderLastName"/>, whose outcome is Consider so a demonstration can
/// show an adverse finding. It answers only for demo clinicians.
/// </summary>
[NoLifetime]
public sealed class SimulatedScreeningVendor : IScreeningVendor
{
    public const string ConsiderLastName = "Hollis";

    public static readonly TimeSpan InvitedAfter = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan InProgressAfter = TimeSpan.FromSeconds(25);
    public static readonly TimeSpan CompleteAfter = TimeSpan.FromSeconds(55);

    private readonly ILogger _logger;

    public SimulatedScreeningVendor(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public string Name(bool isDemo) => "Checkr";

    public bool Available(bool isDemo) => isDemo;

    public Task<VendorOrder> Order(ScreeningOrderRequest request)
    {
        // The safety guard: a simulated vendor never screens a real person.
        if (!request.Contact.IsDemo)
            return Task.FromResult(VendorOrder.No("Screening is not configured."));

        var reference = $"SIM-{Guid.NewGuid():N}"[..20];
        _logger.LogInformation("SIMULATED screening order {Reference}: {Kind} ({Package})", reference, request.Kind, request.Package);
        return Task.FromResult(VendorOrder.Ok(reference));
    }

    public Task<VendorStatus?> GetStatus(VendorStatusRequest request)
    {
        if (!request.IsDemo) return Task.FromResult<VendorStatus?>(null);

        var elapsed = request.AsOf - request.OrderedAt;
        VendorStatus status;
        if (elapsed < InvitedAfter)
            status = new VendorStatus(ScreeningStatusConstants.Ordered, HealthResultConstants.Unknown);
        else if (elapsed < InProgressAfter)
            status = new VendorStatus(ScreeningStatusConstants.Invited, HealthResultConstants.Unknown, $"https://screening.example.test/invite/{request.Reference}");
        else if (elapsed < CompleteAfter)
            status = new VendorStatus(ScreeningStatusConstants.InProgress, HealthResultConstants.Unknown);
        else
        {
            var consider = string.Equals(request.LastName, ConsiderLastName, StringComparison.OrdinalIgnoreCase);
            status = new VendorStatus(ScreeningStatusConstants.Complete, consider ? HealthResultConstants.Consider : HealthResultConstants.Clear,
                Note: consider ? "The vendor asks the employer to consider the findings." : null);
        }

        return Task.FromResult<VendorStatus?>(status);
    }

    public Task<bool> Cancel(string reference, bool isDemo) => Task.FromResult(isDemo);
}

/// <summary>The one registration for <see cref="IScreeningVendor"/>; picks the adapter per call from <c>Simulation:Screening</c> and whether the clinician is a demo one.</summary>
[ScopedLifetime]
public sealed class ScreeningVendor : IScreeningVendor
{
    private readonly SimulationSettings _simulation;
    private readonly IScreeningVendor _real;
    private readonly IScreeningVendor _simulated;

    public ScreeningVendor(SimulationSettings simulation, ScreeningSettings settings, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new CheckrScreeningVendor(settings, loggerFactory.CreateLogger<CheckrScreeningVendor>());
        _simulated = new SimulatedScreeningVendor(loggerFactory.CreateLogger<SimulatedScreeningVendor>());
    }

    private IScreeningVendor For(bool isDemo) => _simulation.Screening && isDemo ? _simulated : _real;

    public string Name(bool isDemo) => For(isDemo).Name(isDemo);

    public bool Available(bool isDemo) => For(isDemo).Available(isDemo);

    public Task<VendorOrder> Order(ScreeningOrderRequest request) => For(request.Contact.IsDemo).Order(request);

    public Task<VendorStatus?> GetStatus(VendorStatusRequest request) => For(request.IsDemo).GetStatus(request);

    public Task<bool> Cancel(string reference, bool isDemo) => For(isDemo).Cancel(reference, isDemo);
}
