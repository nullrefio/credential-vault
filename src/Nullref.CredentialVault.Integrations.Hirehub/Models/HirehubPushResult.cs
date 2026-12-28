namespace Nullref.CredentialVault.Integrations.Hirehub.Models;

public enum HirehubPushOutcome
{
    /// <summary>HireHub had never seen this record and now holds it.</summary>
    Created = 0,

    /// <summary>HireHub already held the record and took the new values.</summary>
    Updated = 1,

    /// <summary>HireHub answered but changed nothing (the payload was older than what it stores).</summary>
    Unchanged = 2,

    /// <summary>Nothing was sent, on purpose: the integration is off, or the record is not one HireHub should hold.</summary>
    Skipped = 3,

    /// <summary>The push did not go through. The reason is in <see cref="HirehubPushResult.Message"/>.</summary>
    Failed = 4,
}

/// <summary>
/// What happened to one clinician pushed to HireHub. The integration never throws at its caller (a profile save must not
/// fail because an outside system is down), so every outcome, a failure included, comes back as one of these.
/// </summary>
public sealed class HirehubPushResult
{
    public HirehubPushOutcome Outcome { get; init; }

    /// <summary>The Credential Vault clinician this was about.</summary>
    public Guid EntityId { get; init; }

    /// <summary>The id HireHub knows the record by: ours, see <see cref="HirehubExternalId"/>.</summary>
    public string ExternalId { get; init; } = string.Empty;

    /// <summary>HireHub's own id for the candidate, when it answered with one.</summary>
    public Guid? HirehubId { get; init; }

    /// <summary>HireHub's stable machine-readable error code (<c>validation_failed</c>, ...). Match on this, never the text.</summary>
    public string? Code { get; init; }

    public string? Message { get; init; }

    /// <summary>A problem that will hit every record the same way (bad token, inactive client), so a sync stops.</summary>
    public bool IsFatal { get; init; }

    public bool Succeeded => Outcome != HirehubPushOutcome.Failed;

    public static HirehubPushResult Skipped(Guid entityId, string externalId, string message) => new()
    {
        Outcome = HirehubPushOutcome.Skipped,
        EntityId = entityId,
        ExternalId = externalId,
        Message = message,
    };

    public static HirehubPushResult Failed(Guid entityId, string externalId, string message, string? code = null, bool isFatal = false) => new()
    {
        Outcome = HirehubPushOutcome.Failed,
        EntityId = entityId,
        ExternalId = externalId,
        Message = message,
        Code = code,
        IsFatal = isFatal,
    };

    public static HirehubPushResult Sent(Guid entityId, string externalId, Guid? hirehubId, bool created, bool applied) => new()
    {
        Outcome = created ? HirehubPushOutcome.Created : applied ? HirehubPushOutcome.Updated : HirehubPushOutcome.Unchanged,
        EntityId = entityId,
        ExternalId = externalId,
        HirehubId = hirehubId,
    };
}
