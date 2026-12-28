using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Models;
using Nullref.CredentialVault.Integrations.Hirehub.Models;
using Nullref.CredentialVault.Integrations.Hirehub.Services;
using Nullref.CredentialVault.Integrations.Hirehub.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Services;

public interface IIntegrationService
{
    /// <summary>How HireHub, the job board and the vendor management systems are doing.</summary>
    [QueryMethod("Status")]
    Task<IntegrationStatusModel> GetStatus();

    /// <summary>Whether a clinician is in HireHub and the standing it was last sent.</summary>
    [QueryMethod("ForClinician")]
    Task<ClinicianIntegrationModel> GetForClinician(Guid clinicianId);

    /// <summary>Pushes every active clinician's standing to HireHub now (Admin).</summary>
    [CommandMethod("PushNow")]
    Task<PushRunModel> CreatePush();

    /// <summary>The sweep: every clinician when the last full push is over a day old, otherwise only those whose standing changed. Acts as the system.</summary>
    Task<PushRunModel> RunStandingPush(bool onlyIfEnabled);
}

[ScopedLifetime]
public class IntegrationService : ServiceBase, IIntegrationService
{
    public const string HirehubService = "HireHub";
    public const string JobBoardService = "JobBoard";
    public const string VmsService = "Vms";
    public const string StandingPushKind = "StandingPush";
    public const string FullSweepKind = "StandingSweepFull";
    public const int BatchSize = 250;

    private readonly IHirehubStandingClient _client;
    private readonly ICredentialSummaryService _summaries;
    private readonly IntegrationsSettings _settings;
    private readonly SimulationSettings _simulation;

    public IntegrationService(
        IServiceConfiguration serviceConfiguration,
        IHirehubStandingClient client,
        ICredentialSummaryService summaries,
        IntegrationsSettings settings,
        SimulationSettings simulation)
        : base(serviceConfiguration)
    {
        _client = client.ThrowIfArgumentNull();
        _summaries = summaries.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
        _simulation = simulation.ThrowIfArgumentNull();
    }

    public async Task<IntegrationStatusModel> GetStatus()
    {
        await GetCallerStaff();
        var since = _dateService.CurrentDate.AddDays(-7);
        var events = await _context.IntegrationEvent.AsNoTracking()
            .Where(x => x.OccurredTimestamp >= since && x.Kind != FullSweepKind)
            .OrderByDescending(x => x.OccurredTimestamp)
            .Select(x => new { x.Service, x.Outcome, x.Message, x.OccurredTimestamp })
            .ToListAsync();
        var lastEver = await _context.IntegrationEvent.AsNoTracking()
            .Where(x => x.Kind != FullSweepKind && x.Outcome != IntegrationOutcomeConstants.Skipped)
            .GroupBy(x => x.Service)
            .Select(g => new { Service = g.Key, Last = g.Max(x => x.OccurredTimestamp) })
            .ToListAsync();

        var hirehubConnected = _client.Available(true) || _client.Available(false);
        var jobBoardConnected = await _context.PartnerApiKey.AnyAsync(x => x.RevokedTimestamp == null);
        var vmsConnected = _simulation.Vms && await _context.Facility.AnyAsync(x => x.VmsKind != VmsKindConstants.None && x.VmsKind != VmsKindConstants.Unknown && x.IsActive);

        IntegrationCardModel Card(string service, bool connected)
        {
            var mine = events.Where(x => x.Service == service && x.Outcome != IntegrationOutcomeConstants.Skipped).ToList();
            return new IntegrationCardModel
            {
                Service = service,
                Connected = connected,
                LastActivityTimestamp = lastEver.FirstOrDefault(x => x.Service == service)?.Last.ToLocalDateTime(),
                ItemsLast7Days = mine.Count(x => x.Outcome == IntegrationOutcomeConstants.Succeeded),
                FailuresLast7Days = mine.Count(x => x.Outcome == IntegrationOutcomeConstants.Failed),
                RecentErrors = mine.Where(x => x.Outcome == IntegrationOutcomeConstants.Failed).Take(5)
                    .Select(x => new IntegrationErrorModel { OccurredTimestamp = x.OccurredTimestamp.ToLocalDateTime(), Message = x.Message ?? "It failed." }).ToList(),
            };
        }

        return new IntegrationStatusModel
        {
            Cards = [Card(HirehubService, hirehubConnected), Card(JobBoardService, jobBoardConnected), Card(VmsService, vmsConnected)],
        };
    }

    public async Task<ClinicianIntegrationModel> GetForClinician(Guid clinicianId)
    {
        await GetCallerStaff();
        if (!await _context.Clinician.AnyAsync(x => x.Id == clinicianId && x.DeletedAt == null))
            throw new EntityNotFoundException(nameof(_context.Clinician));

        var last = await _context.IntegrationEvent.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.Service == HirehubService && x.Kind == StandingPushKind && x.Outcome == IntegrationOutcomeConstants.Succeeded)
            .OrderByDescending(x => x.OccurredTimestamp)
            .Select(x => new { x.Detail, x.OccurredTimestamp })
            .FirstOrDefaultAsync();
        return new ClinicianIntegrationModel
        {
            ClinicianId = clinicianId,
            InHirehub = last is not null,
            Standing = last?.Detail,
            LastPushedTimestamp = last?.OccurredTimestamp.ToLocalDateTime(),
        };
    }

    public async Task<PushRunModel> CreatePush()
    {
        await GetCallerStaff(StaffRoleConstants.Admin);
        return await Push(full: true);
    }

    public async Task<PushRunModel> RunStandingPush(bool onlyIfEnabled)
    {
        if (onlyIfEnabled && !_settings.HirehubPushEnabled) return new PushRunModel();

        var since = _dateService.CurrentDate.AddHours(-24);
        var fullDone = await _context.IntegrationEvent.AnyAsync(x => x.Service == HirehubService && x.Kind == FullSweepKind && x.OccurredTimestamp >= since);
        return await Push(full: !fullDone);
    }

    private async Task<PushRunModel> Push(bool full)
    {
        var now = _dateService.CurrentDate;
        var clinicians = await _context.Clinician.AsNoTracking()
            .Where(x => x.IsActive && x.DeletedAt == null)
            .Select(x => new { x.Id, x.IsDemo })
            .ToListAsync();
        var ids = clinicians.Select(x => x.Id).ToList();
        var summaries = (await _summaries.Get(ids)).ToDictionary(x => x.ClinicianId);

        var lastPushed = new Dictionary<Guid, string?>();
        var history = await _context.IntegrationEvent.AsNoTracking()
            .Where(x => x.Service == HirehubService && x.Kind == StandingPushKind && x.Outcome == IntegrationOutcomeConstants.Succeeded && x.ClinicianId != null)
            .OrderByDescending(x => x.OccurredTimestamp)
            .Select(x => new { x.ClinicianId, x.Detail })
            .ToListAsync();
        foreach (var row in history) lastPushed.TryAdd(row.ClinicianId!.Value, row.Detail);

        var items = clinicians
            .Where(x => summaries.ContainsKey(x.Id))
            .Where(x => full || !lastPushed.TryGetValue(x.Id, out var word) || word != summaries[x.Id].Standing.ToString())
            .Select(x => new StandingItem(x.Id, HirehubExternalId.For(x.Id), x.IsDemo, lastPushed.ContainsKey(x.Id), summaries[x.Id]))
            .ToList();

        var run = new PushRunModel();
        var pushed = 0;
        var failed = 0;
        var skipped = 0;
        foreach (var chunk in items.Chunk(BatchSize))
        {
            var results = await _client.PushBatch(chunk);
            for (var i = 0; i < chunk.Length; i++)
            {
                var result = results[i];
                if (result.Outcome == StandingPushOutcome.NotConfigured)
                {
                    skipped++;
                    continue;
                }

                if (result.Succeeded) pushed++; else failed++;
                _context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
                {
                    Service = HirehubService,
                    Kind = StandingPushKind,
                    ClinicianId = chunk[i].ClinicianId,
                    Outcome = result.Succeeded ? IntegrationOutcomeConstants.Succeeded : IntegrationOutcomeConstants.Failed,
                    Detail = chunk[i].Summary.Standing.ToString(),
                    Message = Trim(result.Message),
                    OccurredTimestamp = now,
                });
            }
        }

        if (full && (skipped < items.Count || items.Count == 0))
        {
            _context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
            {
                Service = HirehubService, Kind = FullSweepKind, Outcome = IntegrationOutcomeConstants.Succeeded, Message = $"{pushed} pushed, {failed} failed", OccurredTimestamp = now,
            });
        }

        await _context.SaveChangesAsync();
        run.Pushed = pushed;
        run.Failed = failed;
        run.Skipped = skipped;
        return run;
    }

    private static string? Trim(string? message)
        => message is null ? null : message.Length <= DbEntity.IntegrationEvent.MaxLengthValues.Message ? message : message[..DbEntity.IntegrationEvent.MaxLengthValues.Message];
}
