namespace Nullref.CredentialVault.Integrations.Hirehub.Services;

/// <summary>
/// Sends clinicians' credential standing to HireHub (<c>POST /candidates/standing:batch</c>, see <c>docs/hirehub-credential-standing-proposal.md</c>).
/// Never throws; every outcome is a value.
/// </summary>
public interface IHirehubStandingClient
{
    /// <summary>Whether a push for a clinician of this kind would reach a working HireHub.</summary>
    bool Available(bool isDemo);

    /// <summary>One result per item, in order.</summary>
    Task<IReadOnlyList<StandingItemResult>> PushBatch(IReadOnlyList<StandingItem> items);
}

/// <summary>The real adapter. The route does not exist in HireHub yet, so it answers NotConfigured for every item.</summary>
[NoLifetime]
public sealed class HirehubStandingClient : IHirehubStandingClient
{
    private readonly HirehubSettings _settings;
    private readonly ILogger _logger;

    public HirehubStandingClient(HirehubSettings settings, ILogger logger)
    {
        _settings = settings.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(bool isDemo) => false;

    public Task<IReadOnlyList<StandingItemResult>> PushBatch(IReadOnlyList<StandingItem> items)
    {
        // TODO(sim): HireHub has not agreed or built the route (proposal awaiting its owner); until then SimulatedHirehubClient returns Created/Updated per item.
        _logger.LogWarning("HireHub's standing route is not built; {Count} standing(s) were not sent.", items.Count);
        var message = _settings.IsConfigured ? "HireHub does not take standing yet." : "HireHub is not configured.";
        return Task.FromResult<IReadOnlyList<StandingItemResult>>(items.Select(x => new StandingItemResult(x.ClinicianId, StandingPushOutcome.NotConfigured, message)).ToList());
    }
}

/// <summary>Behaves like HireHub on invented data: Created the first time a clinician is pushed, Updated after. Answers only for demo clinicians.</summary>
[NoLifetime]
public sealed class SimulatedHirehubClient : IHirehubStandingClient
{
    private readonly ILogger _logger;

    public SimulatedHirehubClient(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(bool isDemo) => isDemo;

    public Task<IReadOnlyList<StandingItemResult>> PushBatch(IReadOnlyList<StandingItem> items)
    {
        _logger.LogInformation("SIMULATED HireHub standing push of {Count} clinician(s).", items.Count);
        return Task.FromResult<IReadOnlyList<StandingItemResult>>(items.Select(x => !x.IsDemo
            ? new StandingItemResult(x.ClinicianId, StandingPushOutcome.NotConfigured, "HireHub is not configured.")
            : new StandingItemResult(x.ClinicianId, x.PreviouslyPushed ? StandingPushOutcome.Updated : StandingPushOutcome.Created)).ToList());
    }
}

/// <summary>The one registration for <see cref="IHirehubStandingClient"/>; picks the adapter per clinician from <c>Simulation:Hirehub</c> and whether the clinician is a demo one.</summary>
[ScopedLifetime]
public sealed class HirehubStandingDispatcher : IHirehubStandingClient
{
    private readonly SimulationSettings _simulation;
    private readonly IHirehubStandingClient _real;
    private readonly IHirehubStandingClient _simulated;

    public HirehubStandingDispatcher(SimulationSettings simulation, HirehubSettings settings, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new HirehubStandingClient(settings, loggerFactory.CreateLogger<HirehubStandingClient>());
        _simulated = new SimulatedHirehubClient(loggerFactory.CreateLogger<SimulatedHirehubClient>());
    }

    private IHirehubStandingClient For(bool isDemo) => _simulation.Hirehub && isDemo ? _simulated : _real;

    public bool Available(bool isDemo) => For(isDemo).Available(isDemo);

    public async Task<IReadOnlyList<StandingItemResult>> PushBatch(IReadOnlyList<StandingItem> items)
    {
        var results = new StandingItemResult[items.Count];
        foreach (var group in items.Select((item, index) => (item, index)).GroupBy(x => x.item.IsDemo))
        {
            var rows = group.ToList();
            var answers = await For(group.Key).PushBatch(rows.Select(x => x.item).ToList());
            for (var i = 0; i < rows.Count; i++) results[rows[i].index] = answers[i];
        }

        return results;
    }
}
