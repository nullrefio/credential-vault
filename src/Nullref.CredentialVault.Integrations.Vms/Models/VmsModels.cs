namespace Nullref.CredentialVault.Integrations.Vms.Models;

/// <summary>What a vendor management system needs to take a clinician's packet for one assignment.</summary>
public sealed record VmsSubmitRequest(
    Guid AssignmentId,
    string ClinicianName,
    string FacilityName,
    string? FacilityCode,
    VmsKindConstants Kind,
    Guid PacketId,
    string PacketTitle,
    bool IsDemo);

/// <summary>The system's answer to a submission. <see cref="Reference"/> is its own id for it; with none the submission was not taken.</summary>
public sealed record VmsResult(bool Taken, string? Reference, string? Message)
{
    public static VmsResult Ok(string reference) => new(true, reference, null);

    public static VmsResult No(string message) => new(false, null, message);
}

public sealed record VmsStatusRequest(string Reference, DateTime SubmittedAt, DateTime AsOf, string? FacilityCode, bool IsDemo);

public sealed record VmsStatus(VmsStatusConstants Status, string? Note = null);
