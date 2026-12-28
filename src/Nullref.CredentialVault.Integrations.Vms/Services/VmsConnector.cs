namespace Nullref.CredentialVault.Integrations.Vms.Services;

/// <summary>
/// Sends a cleared clinician's packet to a facility's vendor management system and follows its answer. Never throws; every outcome is a value.
/// </summary>
public interface IVmsConnector
{
    /// <summary>Whether a submission for a facility of this kind would reach a working system.</summary>
    bool Available(VmsKindConstants kind, bool isDemo);

    Task<VmsResult> Submit(VmsSubmitRequest request);

    /// <summary>The submission's status, or null when the system cannot say right now (the caller asks again later).</summary>
    Task<VmsStatus?> GetStatus(VmsStatusRequest request);
}

/// <summary>The real adapter. No vendor management system has been chosen, so it takes nothing.</summary>
[NoLifetime]
public sealed class GenericVmsConnector : IVmsConnector
{
    private readonly ILogger _logger;

    public GenericVmsConnector(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(VmsKindConstants kind, bool isDemo) => false;

    public Task<VmsResult> Submit(VmsSubmitRequest request)
    {
        // TODO(sim): no VMS chosen (E9); the first real one is decided by the first facility that asks. Needs vendor API access per facility or MSP.
        _logger.LogWarning("No vendor management system is connected; the submission for assignment {AssignmentId} was not sent.", request.AssignmentId);
        return Task.FromResult(VmsResult.No("This facility's vendor management system is not connected."));
    }

    public Task<VmsStatus?> GetStatus(VmsStatusRequest request) => Task.FromResult<VmsStatus?>(null);
}

/// <summary>
/// Behaves like a vendor management system on invented data. A submission is Submitted for 30 seconds and then Accepted, except for the facility
/// whose code is <see cref="NeedsInfoFacilityCode"/>, which asks for something more (NeedsInfo, with a note). Answers only for demo clinicians.
/// </summary>
[NoLifetime]
public sealed class SimulatedVmsConnector : IVmsConnector
{
    public const string NeedsInfoFacilityCode = "VMS-LAKE-02";
    public const string NeedsInfoNote = "The facility asks for a TB questionnaire signed this year.";
    public static readonly TimeSpan AnswerAfter = TimeSpan.FromSeconds(30);

    private readonly ILogger _logger;

    public SimulatedVmsConnector(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(VmsKindConstants kind, bool isDemo) => isDemo && kind == VmsKindConstants.Generic;

    public Task<VmsResult> Submit(VmsSubmitRequest request)
    {
        // The safety guard: a simulated system never takes a real person's packet.
        if (!request.IsDemo) return Task.FromResult(VmsResult.No("This facility's vendor management system is not connected."));

        var reference = $"SIM-VMS-{Guid.NewGuid():N}"[..20];
        _logger.LogInformation("SIMULATED VMS submission {Reference} for assignment {AssignmentId}", reference, request.AssignmentId);
        return Task.FromResult(VmsResult.Ok(reference));
    }

    public Task<VmsStatus?> GetStatus(VmsStatusRequest request)
    {
        if (!request.IsDemo) return Task.FromResult<VmsStatus?>(null);

        if (request.AsOf - request.SubmittedAt < AnswerAfter)
            return Task.FromResult<VmsStatus?>(new VmsStatus(VmsStatusConstants.Submitted));

        var needsInfo = string.Equals(request.FacilityCode, NeedsInfoFacilityCode, StringComparison.OrdinalIgnoreCase);
        return Task.FromResult<VmsStatus?>(needsInfo ? new VmsStatus(VmsStatusConstants.NeedsInfo, NeedsInfoNote) : new VmsStatus(VmsStatusConstants.Accepted));
    }
}

/// <summary>The one registration for <see cref="IVmsConnector"/>; picks the adapter per call from <c>Simulation:Vms</c> and whether the clinician is a demo one.</summary>
[ScopedLifetime]
public sealed class VmsConnector : IVmsConnector
{
    private readonly SimulationSettings _simulation;
    private readonly IVmsConnector _real;
    private readonly IVmsConnector _simulated;

    public VmsConnector(SimulationSettings simulation, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new GenericVmsConnector(loggerFactory.CreateLogger<GenericVmsConnector>());
        _simulated = new SimulatedVmsConnector(loggerFactory.CreateLogger<SimulatedVmsConnector>());
    }

    private IVmsConnector For(bool isDemo) => _simulation.Vms && isDemo ? _simulated : _real;

    public bool Available(VmsKindConstants kind, bool isDemo) => For(isDemo).Available(kind, isDemo);

    public Task<VmsResult> Submit(VmsSubmitRequest request) => For(request.IsDemo).Submit(request);

    public Task<VmsStatus?> GetStatus(VmsStatusRequest request) => For(request.IsDemo).GetStatus(request);
}
