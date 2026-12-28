namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Whether a clinician's file meets a facility's requirements for an assignment. Set only by RecomputeAssignmentReadiness. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum ReadinessStatusConstants
{
    [Display(Name = "Unknown")]
    [Description("Not yet worked out")]
    Unknown = 0,

    [Display(Name = "Ready")]
    [Description("Every requirement is met")]
    Ready = 1,

    [Display(Name = "At risk")]
    [Description("Met for now, but something will lapse or still needs checking soon")]
    AtRisk = 2,

    [Display(Name = "Not ready")]
    [Description("One or more requirements are missing, expired or flagged")]
    NotReady = 3,
}
