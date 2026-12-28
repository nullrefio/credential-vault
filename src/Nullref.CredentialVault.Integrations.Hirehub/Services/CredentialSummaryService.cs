namespace Nullref.CredentialVault.Integrations.Hirehub.Services;

public interface ICredentialSummaryService
{
    /// <summary>The roll-up HireHub shows for one clinician, or null when there is no such active clinician.</summary>
    Task<CredentialSummary?> Get(Guid clinicianId);

    /// <summary>The roll-up for many clinicians in two queries (credentials, then exclusion checks), not two per clinician.</summary>
    Task<IReadOnlyList<CredentialSummary>> Get(IReadOnlyCollection<Guid> clinicianIds);
}

/// <summary>Reads the vault's own tables. It does not call HireHub, so it works with the integration switched off.</summary>
[ScopedLifetime]
public sealed class CredentialSummaryService : LoggerContainer, ICredentialSummaryService
{
    private readonly DataContext _context;

    public CredentialSummaryService(ILoggerFactory loggerFactory, DataContext context) : base(loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
    }

    public async Task<CredentialSummary?> Get(Guid clinicianId)
        => (await Get([clinicianId])).FirstOrDefault();

    public async Task<IReadOnlyList<CredentialSummary>> Get(IReadOnlyCollection<Guid> clinicianIds)
    {
        var ids = clinicianIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        var activeIds = await _context.Clinician.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.IsActive && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync();

        var credentials = await _context.Credential.AsNoTracking()
            .Where(x => activeIds.Contains(x.ClinicianId) && x.DeletedAt == null)
            .Select(x => new { x.ClinicianId, x.Status })
            .ToListAsync();

        // The latest check per list decides: a clinician cleared last month who was listed since is listed.
        var checks = await _context.ExclusionCheck.AsNoTracking()
            .Where(x => activeIds.Contains(x.ClinicianId))
            .Select(x => new { x.ClinicianId, x.ListName, x.Outcome, x.CheckedTimestamp })
            .ToListAsync();
        var listed = checks
            .GroupBy(x => new { x.ClinicianId, x.ListName })
            .Select(g => g.OrderByDescending(x => x.CheckedTimestamp).First())
            .Where(x => x.Outcome == ExclusionOutcomeConstants.Listed)
            .Select(x => x.ClinicianId)
            .ToHashSet();

        var now = DateTime.UtcNow;
        return activeIds
            .Select(id => CredentialRollup.Summarise(
                id,
                credentials.Where(x => x.ClinicianId == id).Select(x => x.Status).ToList(),
                listed.Contains(id),
                now))
            .ToList();
    }
}
