namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The <c>Simulation</c> configuration section: one flag per outside service, never combined (standards section 20).
/// A flag that is true makes the service's dispatcher use the simulated adapter, which behaves like the real service on
/// invented data. All default to true while the site runs in demo mode (<see cref="DeploySettings.DemoMode"/>); see
/// <see cref="SimulationGuard"/> for the rule that stops a real deployment running with any of them on.
/// </summary>
public class SimulationSettings
{
    public bool Email { get; set; } = true;
    public bool Sms { get; set; } = true;
    public bool Nursys { get; set; } = true;
    public bool Screening { get; set; } = true;
    public bool DocumentReading { get; set; } = true;
    public bool Hirehub { get; set; } = true;
    public bool Vms { get; set; } = true;

    /// <summary>The flags that are on, by configuration key. Used by the start-up warning and the guard.</summary>
    public IReadOnlyList<string> Active()
    {
        var active = new List<string>();
        if (Email) active.Add(nameof(Email));
        if (Sms) active.Add(nameof(Sms));
        if (Nursys) active.Add(nameof(Nursys));
        if (Screening) active.Add(nameof(Screening));
        if (DocumentReading) active.Add(nameof(DocumentReading));
        if (Hirehub) active.Add(nameof(Hirehub));
        if (Vms) active.Add(nameof(Vms));
        return active;
    }
}

/// <summary>The <c>Deploy</c> configuration section.</summary>
public class DeploySettings
{
    /// <summary>
    /// True for the build made with <c>VITE_DEMO_MODE=true</c> (the public demonstration site). Records that simulated
    /// adapters are allowed to run. The default is false, so a host with no setting refuses to simulate.
    /// </summary>
    public bool DemoMode { get; set; }
}

/// <summary>
/// The start-up rule from plan section 0.1: a simulated adapter may run only in a demo deployment. Called once from
/// <c>Startup</c>; throws so the host does not start, rather than quietly sending nothing.
/// </summary>
public static class SimulationGuard
{
    public static void EnsureAllowed(SimulationSettings simulation, DeploySettings deploy)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(deploy);

        var active = simulation.Active();
        if (active.Count > 0 && !deploy.DemoMode)
            throw new InvalidOperationException(
                $"Simulation:{string.Join(", Simulation:", active)} {(active.Count == 1 ? "is" : "are")} on but Deploy:DemoMode is false. " +
                "A simulated adapter must never run in a real deployment: switch the flag(s) off or set Deploy:DemoMode to true for the demonstration site.");
    }
}
