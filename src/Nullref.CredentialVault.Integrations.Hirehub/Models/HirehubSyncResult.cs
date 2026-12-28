namespace Nullref.CredentialVault.Integrations.Hirehub.Models;

/// <summary>The tally of one sync of clinicians to HireHub.</summary>
public sealed class HirehubSyncResult
{
    /// <summary>Failures kept in <see cref="Failures"/>; the count in <see cref="Failed"/> is always exact.</summary>
    public const int MaxRecordedFailures = 100;

    private readonly List<HirehubPushResult> _failures = [];

    public int Created { get; private set; }
    public int Updated { get; private set; }
    public int Unchanged { get; private set; }
    public int Skipped { get; private set; }
    public int Failed { get; private set; }

    /// <summary>How many records this sync meant to send when it started.</summary>
    public int Planned { get; internal set; }

    public int Total => Created + Updated + Unchanged + Skipped + Failed;

    /// <summary>True when the sync stopped early on a problem that would hit every record (see <see cref="HirehubPushResult.IsFatal"/>).</summary>
    public bool Aborted { get; private set; }

    public string? AbortReason { get; private set; }

    public IReadOnlyList<HirehubPushResult> Failures => _failures;

    internal void Add(HirehubPushResult result)
    {
        switch (result.Outcome)
        {
            case HirehubPushOutcome.Created: Created++; break;
            case HirehubPushOutcome.Updated: Updated++; break;
            case HirehubPushOutcome.Unchanged: Unchanged++; break;
            case HirehubPushOutcome.Skipped: Skipped++; break;
            default:
                Failed++;
                if (_failures.Count < MaxRecordedFailures) _failures.Add(result);
                break;
        }
    }

    internal void Abort(string? reason)
    {
        Aborted = true;
        AbortReason = reason;
    }
}
