using Nullref.NpiData.ApiClient;
using Nullref.CredentialVault.Integrations.NpiData.Models;

namespace Nullref.CredentialVault.Integrations.NpiData.Services;

/// <summary>
/// The only door to NpiData. Never throws (a failure is an <see cref="NpiResult{T}"/> that did not
/// succeed). NpiData matches by NPI, so there is no name-only look-up here by design: a clinician with no
/// NPI goes to manual review, and nothing ever auto-confirms a name-only match.
/// </summary>
public interface INpiDataGateway
{
    /// <summary>Identity, listed licenses, state-board rows and exclusion entries for one NPI.</summary>
    Task<NpiResult<NpiProviderRecord>> GetRecord(string npi, CancellationToken cancellationToken = default);

    /// <summary>
    /// The change feed for a watch list of NPIs, from <paramref name="afterSequence"/>. NpiData caps the
    /// watch list at 5,000 NPIs and the <c>bulk</c> bucket at 10 calls an hour per IP by default.
    /// </summary>
    Task<NpiResult<NpiChangePage>> ReadChanges(IReadOnlyCollection<string> npis, long afterSequence, int limit, CancellationToken cancellationToken = default);
}

public class NpiDataGateway : INpiDataGateway
{
    private readonly NpiDataClient _client;
    private readonly ILogger<NpiDataGateway> _logger;

    public NpiDataGateway(NpiDataClient client, ILogger<NpiDataGateway> logger)
    {
        _client = client.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public async Task<NpiResult<NpiProviderRecord>> GetRecord(string npi, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(npi))
            return NpiResult<NpiProviderRecord>.Fail("No NPI.");

        try
        {
            var p = await _client.Provider.ProviderGetAsync(npi, cancellationToken);
            return NpiResult<NpiProviderRecord>.Ok(Map(npi, p));
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            return NpiResult<NpiProviderRecord>.Ok(new NpiProviderRecord { Npi = npi, Found = false });
        }
        catch (Exception ex)
        {
            // Log the NPI only; never a name or license number.
            _logger.LogWarning(ex, "NpiData record look-up failed for NPI {Npi}", npi);
            return NpiResult<NpiProviderRecord>.Fail("NpiData is unavailable.");
        }
    }

    public async Task<NpiResult<NpiChangePage>> ReadChanges(IReadOnlyCollection<string> npis, long afterSequence, int limit, CancellationToken cancellationToken = default)
    {
        if (npis.Count == 0)
            return NpiResult<NpiChangePage>.Ok(new NpiChangePage { NextAfterSequence = afterSequence });

        try
        {
            var body = new ProviderChangeWatchQueryModel
            {
                AfterSequence = afterSequence,
                Limit = limit,
            };
            foreach (var n in npis.Take(5000)) body.Npis.Add(n);

            var feed = await _client.Provider.QueryAsync(body, cancellationToken);
            return NpiResult<NpiChangePage>.Ok(new NpiChangePage
            {
                NextAfterSequence = feed.NextAfterSequence,
                HasMore = feed.HasMore,
                Items = feed.Items.Select(x => new NpiChange
                {
                    Sequence = x.Sequence,
                    Npi = x.Npi,
                    ChangeType = x.ChangeType.ToString(),
                    Summary = x.Summary,
                    DetectedTimestamp = x.DetectedTimestamp.ToDateTime(),
                }).ToList(),
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "NpiData change-feed read failed after sequence {AfterSequence}", afterSequence);
            return NpiResult<NpiChangePage>.Fail("NpiData is unavailable.");
        }
    }

    private static NpiProviderRecord Map(string npi, ProviderModel p)
    {
        var exclusions = new List<NpiExclusionEntry>();
        foreach (var e in p.Exclusions ?? [])
            exclusions.Add(new NpiExclusionEntry { ListName = "OIG LEIE", IsCurrent = e.IsCurrent, Detail = e.ExclusionTypeText });
        foreach (var e in p.SamExclusions ?? [])
            exclusions.Add(new NpiExclusionEntry { ListName = "SAM.gov", IsCurrent = e.IsCurrent, Detail = e.ExclusionType });
        foreach (var e in p.StateMedicaidExclusions ?? [])
            exclusions.Add(new NpiExclusionEntry { ListName = string.IsNullOrWhiteSpace(e.ListName) ? $"Medicaid {e.StateCode}" : e.ListName, IsCurrent = e.IsCurrent, Detail = e.ActionText });

        return new NpiProviderRecord
        {
            Npi = npi,
            Found = true,
            IsActive = p.IsActive,
            FirstName = p.FirstName,
            LastName = p.LastName,
            Credential = p.Credential,
            PrimaryTaxonomy = p.PrimaryTaxonomy,
            DeactivationDate = p.DeactivationDate.ToDateTime(),
            IsExcluded = p.IsExcluded,
            Exclusions = exclusions,
            ListedLicenses = (p.Taxonomies ?? [])
                .Where(t => !string.IsNullOrWhiteSpace(t.LicenseNumber))
                .Select(t => new NpiListedLicense { StateCode = t.LicenseStateCode, Number = t.LicenseNumber })
                .ToList(),
            StateLicenses = (p.StateLicenses ?? []).Select(l => new NpiStateLicense
            {
                StateCode = l.LicenseStateCode ?? string.Empty,
                Number = l.LicenseNumber ?? string.Empty,
                Found = l.Found,
                Board = l.Board,
                LicenseType = l.LicenseType,
                Status = l.Status,
                IsCurrent = l.IsCurrent,
                IssueDate = l.IssueDate.ToDateTime(),
                ExpirationDate = l.ExpirationDate.ToDateTime(),
                HasPublicDiscipline = l.HasPublicDiscipline,
                DisciplineSummary = l.DisciplineSummary,
            }).ToList(),
        };
    }
}

/// <summary>
/// The gateway for tests and for a host with no NpiData URL configured. Returns whatever it was
/// given, and records the calls. Every unknown NPI is "found = false".
/// </summary>
public class NullNpiDataGateway : INpiDataGateway
{
    public Dictionary<string, NpiProviderRecord> Records { get; } = [];
    public List<NpiChange> Changes { get; } = [];
    public bool Unavailable { get; set; }
    public List<string> RecordCalls { get; } = [];

    public Task<NpiResult<NpiProviderRecord>> GetRecord(string npi, CancellationToken cancellationToken = default)
    {
        RecordCalls.Add(npi);
        if (Unavailable) return Task.FromResult(NpiResult<NpiProviderRecord>.Fail("NpiData is unavailable."));
        return Task.FromResult(NpiResult<NpiProviderRecord>.Ok(
            Records.TryGetValue(npi, out var r) ? r : new NpiProviderRecord { Npi = npi, Found = false }));
    }

    public Task<NpiResult<NpiChangePage>> ReadChanges(IReadOnlyCollection<string> npis, long afterSequence, int limit, CancellationToken cancellationToken = default)
    {
        if (Unavailable) return Task.FromResult(NpiResult<NpiChangePage>.Fail("NpiData is unavailable."));
        var items = Changes.Where(c => c.Sequence > afterSequence && npis.Contains(c.Npi)).OrderBy(c => c.Sequence).Take(limit).ToList();
        return Task.FromResult(NpiResult<NpiChangePage>.Ok(new NpiChangePage
        {
            Items = items,
            NextAfterSequence = items.Count > 0 ? items[^1].Sequence : afterSequence,
            HasMore = Changes.Count(c => c.Sequence > afterSequence && npis.Contains(c.Npi)) > items.Count,
        }));
    }
}
