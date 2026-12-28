namespace Nullref.CredentialVault.Integrations.Hirehub.Services;

public interface IHirehubClinicianService
{
    /// <summary>
    /// Upserts <paramref name="clinician"/> as a HireHub candidate (name, email, phone: that is all HireHub's candidate takes)
    /// as a batch of one. An inactive clinician is not sent. Never throws.
    /// </summary>
    Task<HirehubPushResult> Push(DbEntity.Clinician clinician);

    Task<HirehubPushResult> Push(Guid clinicianId);

    /// <summary>
    /// Pushes every active clinician, or only those created or changed at or after <paramref name="since"/> (UTC),
    /// <see cref="HirehubSettings.SyncBatchSize"/> (never more than HireHub's 250) per request. Stops at the first fatal result.
    /// </summary>
    Task<HirehubSyncResult> Sync(DateTime? since = null);
}

[ScopedLifetime]
public sealed class HirehubClinicianService : HirehubServiceBase, IHirehubClinicianService
{
    public HirehubClinicianService(
        ILoggerFactory loggerFactory,
        DataContext context,
        HirehubSettings settings,
        IHireHubIntegrationClient client)
        : base(loggerFactory, context, settings, client)
    {
    }

    public async Task<HirehubPushResult> Push(DbEntity.Clinician clinician)
    {
        clinician.ThrowIfArgumentNull();
        return (await PushBatch([clinician]))[0];
    }

    public async Task<HirehubPushResult> Push(Guid clinicianId)
    {
        if (!_settings.IsConfigured)
        {
            return HirehubPushResult.Skipped(clinicianId, HirehubExternalId.For(clinicianId), "The HireHub integration is disabled or not configured.");
        }

        try
        {
            var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == clinicianId && x.DeletedAt == null);
            return clinician is null
                ? HirehubPushResult.Failed(clinicianId, HirehubExternalId.For(clinicianId), $"Clinician {clinicianId} was not found.", "entity_not_found")
                : (await PushBatch([clinician]))[0];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Reading clinician {ClinicianId} for HireHub failed.", clinicianId);
            return HirehubPushResult.Failed(clinicianId, HirehubExternalId.For(clinicianId), $"The clinician could not be read: {exception.Message}");
        }
    }

    public async Task<HirehubSyncResult> Sync(DateTime? since = null)
    {
        var result = new HirehubSyncResult();
        if (!_settings.IsConfigured)
        {
            result.Abort("The HireHub integration is disabled or not configured.");
            return result;
        }

        var query = _context.Clinician.AsNoTracking().Where(x => x.IsActive && x.DeletedAt == null);
        if (since is { } from)
        {
            query = query.Where(x => x.ModifiedTimestamp >= from || x.CreatedTimestamp >= from);
        }

        var ids = await query.OrderBy(x => x.CreatedTimestamp).Select(x => x.Id).ToListAsync();
        result.Planned = ids.Count;

        var chunkSize = Math.Clamp(_settings.SyncBatchSize, 1, CandidateClientExtensions.MaxBatchSize);
        foreach (var chunk in ids.Chunk(chunkSize))
        {
            var rows = await _context.Clinician.AsNoTracking().Where(x => chunk.Contains(x.Id)).OrderBy(x => x.CreatedTimestamp).ToListAsync();
            HirehubPushResult? fatal = null;
            foreach (var pushed in await PushBatch(rows))
            {
                result.Add(pushed);
                if (pushed.IsFatal) fatal ??= pushed;
            }

            if (fatal is not null)
            {
                result.Abort(fatal.Message);
                break;
            }
        }

        return result;
    }

    private async Task<IReadOnlyList<HirehubPushResult>> PushBatch(IReadOnlyList<DbEntity.Clinician> clinicians)
    {
        var results = new HirehubPushResult[clinicians.Count];
        var pending = new List<(int Index, DbEntity.Clinician Clinician, BatchIntegrationCandidateItemModel Item)>();
        for (var i = 0; i < clinicians.Count; i++)
        {
            var clinician = clinicians[i];
            if (!clinician.IsActive || clinician.DeletedAt is not null)
            {
                results[i] = HirehubPushResult.Skipped(clinician.Id, HirehubExternalId.For(clinician.Id), "An inactive clinician is not sent to HireHub.");
                continue;
            }

            pending.Add((i, clinician, clinician.ToHirehubModel()));
        }

        if (pending.Count == 0) return results;

        var sent = await ExecuteBatch(
            pending,
            x => (x.Clinician.Id, x.Item.ExternalId),
            async batch =>
            {
                var response = await _client.Candidates.UpsertBatchAsync(
                    null, new BatchUpsertIntegrationCandidatesModel { Items = new Collection<BatchIntegrationCandidateItemModel>(batch.Select(x => x.Item).ToList()) });
                var answers = ByExternalId(response.Items, x => x.ExternalId);
                return (IReadOnlyList<HirehubPushResult>)batch.Select(x =>
                {
                    var entityId = x.Clinician.Id;
                    var externalId = x.Item.ExternalId;
                    return answers.TryGetValue(externalId, out var answer)
                        ? ToResult(entityId, externalId, answer.Status, answer.Error,
                            (created, applied) => HirehubPushResult.Sent(entityId, externalId, answer.Candidate?.CandidateId, created, applied))
                        : MissingAnswer(entityId, externalId);
                }).ToList();
            });

        for (var i = 0; i < pending.Count; i++)
        {
            results[pending[i].Index] = sent[i];
        }

        return results;
    }
}
