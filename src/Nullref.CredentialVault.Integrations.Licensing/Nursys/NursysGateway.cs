using System.Security.Cryptography;
using System.Text;
using Nullref.CredentialVault.Integrations.Licensing.Services;

namespace Nullref.CredentialVault.Integrations.Licensing.Nursys;

/// <summary>
/// NCSBN's Nursys: QuickConfirm (is this nurse license current, and is it multistate) and e-Notify (tell us when a watched license
/// changes or is disciplined). Never throws; every outcome is a value (standards section 8 seams).
/// </summary>
public interface INursysGateway
{
    /// <summary>Whether a request for this clinician would be answered by a working source (the simulated one only for demo clinicians).</summary>
    bool Available(bool isDemo);

    Task<NursysLicenseResult> QuickConfirm(NursysLookup lookup);

    Task<NursysAck> Enroll(NursysLookup lookup);

    Task<NursysAck> Unenroll(NursysEnrollmentRef enrollment);

    Task<IReadOnlyList<NursysNotification>> ReadNotifications(IReadOnlyCollection<NursysEnrollmentRef> enrolled, DateTime since);
}

/// <summary>The real adapter: NCSBN Nursys QuickConfirm and e-Notify for Institutions.</summary>
[NoLifetime]
public sealed class NcsbnNursysGateway : INursysGateway
{
    private readonly NursysSettings _settings;
    private readonly ILogger _logger;

    public NcsbnNursysGateway(NursysSettings settings, ILogger logger)
    {
        _settings = settings.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(bool isDemo) => false;

    public Task<NursysLicenseResult> QuickConfirm(NursysLookup lookup)
    {
        // TODO(sim): NCSBN e-Notify for Institutions enrollment (free for institutions per ncsbn.org/nursys); confirm a staffing agency qualifies, get the institution code and API access; see docs/sources.md section 3.
        _logger.LogWarning("The Nursys gateway is not built; {State} license was not checked.", lookup.StateCode);
        return Task.FromResult(NursysLicenseResult.NotConfigured(_settings.IsConfigured ? "The Nursys gateway is not built yet." : "Nursys is not configured."));
    }

    public Task<NursysAck> Enroll(NursysLookup lookup) => Task.FromResult(NursysAck.No("Nursys is not configured."));

    public Task<NursysAck> Unenroll(NursysEnrollmentRef enrollment) => Task.FromResult(NursysAck.No("Nursys is not configured."));

    public Task<IReadOnlyList<NursysNotification>> ReadNotifications(IReadOnlyCollection<NursysEnrollmentRef> enrolled, DateTime since)
        => Task.FromResult<IReadOnlyList<NursysNotification>>([]);
}

/// <summary>
/// Behaves like Nursys on invented data, decided by the last digits of the license number so a demonstration can show each case:
/// ends <c>00</c> is not found (a typo), <c>99</c> shows a different expiry date than the one recorded (a discrepancy), <c>77</c>
/// is clean when checked but is reported for discipline by e-Notify, once. Anything else is active and matches what was recorded.
/// </summary>
[NoLifetime]
public sealed class SimulatedNursysGateway : INursysGateway
{
    private readonly ILogger _logger;

    public SimulatedNursysGateway(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(bool isDemo) => isDemo;

    public Task<NursysLicenseResult> QuickConfirm(NursysLookup lookup)
    {
        // The safety guard: a simulated source never speaks about a real person.
        if (!lookup.IsDemo)
            return Task.FromResult(NursysLicenseResult.NotConfigured("Nursys is not configured."));

        var number = LicenseNumberTail(lookup.LicenseNumber);
        if (string.IsNullOrWhiteSpace(lookup.LastName) || number.EndsWith("00", StringComparison.Ordinal))
            return Task.FromResult(NursysLicenseResult.Missing());

        var recorded = lookup.RecordedExpiryDate ?? DateTime.UtcNow.Date.AddYears(2);
        var expiry = number.EndsWith("99", StringComparison.Ordinal) ? recorded.AddYears(-1) : recorded;
        var state = lookup.StateCode.ToUpperInvariant();
        var multistate = lookup.Kind != NursysLicenseKind.Aprn && CompactJurisdictionDefaults.ImplementedStates.Contains(state);
        var type = lookup.Kind switch { NursysLicenseKind.Lpn => "LPN/VN", NursysLicenseKind.Aprn => "APRN", _ => "RN" };

        var raw = string.Join('|', state, number, type, expiry.ToString("yyyy-MM-dd"), multistate);
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
        _logger.LogInformation("SIMULATED Nursys QuickConfirm {State} {Type} ...{Tail}: active, expires {Expiry:yyyy-MM-dd}, multistate {Multistate}", state, type, number[^Math.Min(3, number.Length)..], expiry, multistate);

        return Task.FromResult(new NursysLicenseResult(NursysOutcome.Found, NursysLicenseStatus.Active, type, expiry, multistate, multistate ? state : null, RawResponseHash: hash));
    }

    public Task<NursysAck> Enroll(NursysLookup lookup) => Task.FromResult(lookup.IsDemo ? NursysAck.Ok() : NursysAck.No("Nursys is not configured."));

    public Task<NursysAck> Unenroll(NursysEnrollmentRef enrollment) => Task.FromResult(NursysAck.Ok());

    public Task<IReadOnlyList<NursysNotification>> ReadNotifications(IReadOnlyCollection<NursysEnrollmentRef> enrolled, DateTime since)
    {
        var seeded = enrolled
            .Where(x => x.IsDemo && x.LastNotificationTimestamp is null && LicenseNumberTail(x.LicenseNumber).EndsWith("77", StringComparison.Ordinal))
            .Select(x => new NursysNotification(x.EnrollmentId, NursysNotificationKind.Discipline,
                $"Nursys e-Notify: the {x.StateCode} board reported a disciplinary action on this license (reprimand and a practice monitoring period).", DateTime.UtcNow))
            .ToList();
        return Task.FromResult<IReadOnlyList<NursysNotification>>(seeded);
    }

    private static string LicenseNumberTail(string number) => LicenseNumber.Normalize(number);
}

/// <summary>The one registration for <see cref="INursysGateway"/>; picks the adapter per call from <c>Simulation:Nursys</c> and whether the clinician is a demo one.</summary>
[ScopedLifetime]
public sealed class NursysGateway : INursysGateway
{
    private readonly SimulationSettings _simulation;
    private readonly INursysGateway _real;
    private readonly INursysGateway _simulated;

    public NursysGateway(SimulationSettings simulation, NursysSettings settings, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new NcsbnNursysGateway(settings, loggerFactory.CreateLogger<NcsbnNursysGateway>());
        _simulated = new SimulatedNursysGateway(loggerFactory.CreateLogger<SimulatedNursysGateway>());
    }

    private INursysGateway For(bool isDemo) => _simulation.Nursys && isDemo ? _simulated : _real;

    public bool Available(bool isDemo) => For(isDemo).Available(isDemo);

    public Task<NursysLicenseResult> QuickConfirm(NursysLookup lookup) => For(lookup.IsDemo).QuickConfirm(lookup);

    public Task<NursysAck> Enroll(NursysLookup lookup) => For(lookup.IsDemo).Enroll(lookup);

    public Task<NursysAck> Unenroll(NursysEnrollmentRef enrollment) => For(enrollment.IsDemo).Unenroll(enrollment);

    public async Task<IReadOnlyList<NursysNotification>> ReadNotifications(IReadOnlyCollection<NursysEnrollmentRef> enrolled, DateTime since)
    {
        var demo = enrolled.Where(x => x.IsDemo).ToList();
        var rest = enrolled.Where(x => !x.IsDemo).ToList();
        var found = new List<NursysNotification>();
        if (_simulation.Nursys && demo.Count > 0)
            found.AddRange(await _simulated.ReadNotifications(demo, since));
        else
            rest.AddRange(demo);
        if (rest.Count > 0)
            found.AddRange(await _real.ReadNotifications(rest, since));
        return found;
    }
}
