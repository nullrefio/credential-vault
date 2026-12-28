namespace Nullref.CredentialVault.Integrations.Licensing.Models;

/// <summary>What a verifier is asked to check. Plain data, so a verifier needs no database.</summary>
public class LicenseCheckRequest
{
    public Guid CredentialId { get; init; }
    public Guid ClinicianId { get; init; }
    public string? Npi { get; init; }
    public string StateCode { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;

    /// <summary>The clinician's profession as recorded (for example "Registered Nurse"), used to tell a nurse license from another.</summary>
    public string? Profession { get; init; }

    /// <summary>The credential's sub-type when it has one (for example "RN" or "APRN").</summary>
    public string? SubType { get; init; }

    /// <summary>True only for a clinician created by MockData. A simulated source may answer for these and nobody else.</summary>
    public bool IsDemo { get; init; }
    public DateTime? RecordedExpiryDate { get; init; }

    /// <summary>Set only when a person made the check; the manual verifier turns it into a result.</summary>
    public ManualCheckInput? Manual { get; init; }
}

public class ManualCheckInput
{
    public VerificationStatusConstants Status { get; init; }
    public Guid CheckedByUserId { get; init; }
    public Guid? EvidenceDocumentId { get; init; }
    public string? Notes { get; init; }
    public DateTime? ObservedExpiryDate { get; init; }
}

public class LicenseCheckResult
{
    /// <summary>False means this verifier could not produce a result (so the caller falls back to a person).</summary>
    public bool Handled { get; init; }
    public VerificationSourceConstants Source { get; init; }
    public VerificationStatusConstants Status { get; init; }
    public string? Notes { get; init; }
    public string? RawResponseHash { get; init; }
    public DateTime? ObservedExpiryDate { get; init; }
    public Guid? CheckedByUserId { get; init; }
    public Guid? EvidenceDocumentId { get; init; }

    /// <summary>Set by a source that knows, as Nursys does: whether the license is honoured across the Nurse Licensure Compact. Null means the source does not say.</summary>
    public bool? IsMultistate { get; init; }

    /// <summary>The compact home state, when <see cref="IsMultistate"/> is true.</summary>
    public string? HomeState { get; init; }

    public static LicenseCheckResult NotHandled(VerificationSourceConstants source)
        => new() { Handled = false, Source = source, Status = VerificationStatusConstants.Pending };
}
