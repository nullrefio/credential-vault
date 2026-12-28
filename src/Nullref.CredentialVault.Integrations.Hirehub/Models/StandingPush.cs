namespace Nullref.CredentialVault.Integrations.Hirehub.Models;

/// <summary>One clinician's standing, as sent to HireHub's standing route. Counts and one word only.</summary>
public sealed record StandingItem(Guid ClinicianId, string ExternalId, bool IsDemo, bool PreviouslyPushed, CredentialSummary Summary);

public enum StandingPushOutcome
{
    Created = 0,
    Updated = 1,
    Failed = 2,

    /// <summary>The connection is not set up, so nothing was sent.</summary>
    NotConfigured = 3,
}

public sealed record StandingItemResult(Guid ClinicianId, StandingPushOutcome Outcome, string? Message = null)
{
    public bool Succeeded => Outcome is StandingPushOutcome.Created or StandingPushOutcome.Updated;
}
