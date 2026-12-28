namespace Nullref.CredentialVault.Integrations.Hirehub.Services;

/// <summary>
/// What the push services share: the kill switch, and turning every way a call to HireHub can go wrong into a
/// <see cref="HirehubPushResult"/> instead of an exception.
/// </summary>
public abstract class HirehubServiceBase : LoggerContainer
{
    private static readonly HashSet<string> s_fatalCodes =
    [
        "token_not_bound_to_client",
        "integration_client_inactive",
        "too_many_failed_authentications",
        "rate_limit_exceeded",
    ];

    protected readonly DataContext _context;
    protected readonly HirehubSettings _settings;
    protected readonly IHireHubIntegrationClient _client;

    protected HirehubServiceBase(
        ILoggerFactory loggerFactory,
        DataContext context,
        HirehubSettings settings,
        IHireHubIntegrationClient client)
        : base(loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
        _client = client.ThrowIfArgumentNull();
    }

    /// <summary>Whether a failure would hit every record the same way (bad token, inactive client, rate limit).</summary>
    protected static bool IsFatal(int status, string? code)
        => status is 401 or 429 || (code is not null && s_fatalCodes.Contains(code));

    /// <summary>
    /// One <c>:batch</c> request for many records. <paramref name="call"/> returns one result per item, in order. It never
    /// throws: a request that fails as a whole fails every item in it with the same reason, so the caller still has one
    /// result per record. Nothing is sent when the integration is off.
    /// </summary>
    protected async Task<IReadOnlyList<HirehubPushResult>> ExecuteBatch<T>(
        IReadOnlyList<T> items,
        Func<T, (Guid EntityId, string ExternalId)> identify,
        Func<IReadOnlyList<T>, Task<IReadOnlyList<HirehubPushResult>>> call)
    {
        List<HirehubPushResult> ForEach(Func<Guid, string, HirehubPushResult> make)
            => items.Select(item => { var (entityId, externalId) = identify(item); return make(entityId, externalId); }).ToList();

        if (!_settings.IsConfigured)
        {
            return ForEach((entityId, externalId) =>
                HirehubPushResult.Skipped(entityId, externalId, "The HireHub integration is disabled or not configured."));
        }

        var label = $"batch of {items.Count}";
        try
        {
            return await call(items);
        }
        catch (ApiException<IntegrationProblem> exception)
        {
            var problem = exception.Result;
            var message = $"{problem?.Code ?? exception.StatusCode.ToString()}: {problem?.Detail ?? problem?.Title ?? exception.Message}";
            _logger.LogWarning(exception, "HireHub push of {Label} failed ({Status} {Code}).", label, exception.StatusCode, problem?.Code);
            var fatal = IsFatal(exception.StatusCode, problem?.Code);
            return ForEach((entityId, externalId) =>
                HirehubPushResult.Failed(entityId, externalId, message, problem?.Code ?? (exception.StatusCode == 401 ? "unauthorized" : null), fatal));
        }
        catch (ApiException exception)
        {
            _logger.LogWarning(exception, "HireHub push of {Label} failed ({Status}).", label, exception.StatusCode);
            var fatal = IsFatal(exception.StatusCode, null);
            return ForEach((entityId, externalId) =>
                HirehubPushResult.Failed(entityId, externalId, $"HireHub answered {exception.StatusCode}.", exception.StatusCode == 401 ? "unauthorized" : null, fatal));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "HireHub push of {Label} failed.", label);
            return ForEach((entityId, externalId) =>
                HirehubPushResult.Failed(entityId, externalId, $"HireHub could not be reached: {exception.Message}"));
        }
    }

    /// <summary>
    /// The outcome of one item of a HireHub batch answer: <c>Created</c> and <c>Updated</c> are what they say, <c>Ignored</c>
    /// is a stale <c>SourceUpdatedAt</c> and comes back <see cref="HirehubPushOutcome.Unchanged"/>, and <c>Failed</c> carries
    /// HireHub's own error code.
    /// </summary>
    protected static HirehubPushResult ToResult(
        Guid entityId,
        string externalId,
        IntegrationBatchItemStatusConstants status,
        IntegrationBatchErrorModel? error,
        Func<bool, bool, HirehubPushResult> sent)
        => status switch
        {
            IntegrationBatchItemStatusConstants.Created => sent(true, true),
            IntegrationBatchItemStatusConstants.Updated => sent(false, true),
            IntegrationBatchItemStatusConstants.Ignored => sent(false, false),
            _ => HirehubPushResult.Failed(
                entityId,
                externalId,
                $"{error?.Code ?? "failed"}: {error?.Message}",
                error?.Code,
                isFatal: IsFatal(error?.Status ?? 0, error?.Code)),
        };

    /// <summary>HireHub's per-item answers by external id (the first one wins for a repeated id).</summary>
    protected static Dictionary<string, T> ByExternalId<T>(IEnumerable<T> answers, Func<T, string> externalId)
    {
        var map = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var answer in answers)
        {
            map.TryAdd(externalId(answer), answer);
        }

        return map;
    }

    protected static HirehubPushResult MissingAnswer(Guid entityId, string externalId)
        => HirehubPushResult.Failed(entityId, externalId, "HireHub's batch answer had no result for this clinician.", "missing_batch_result");
}
