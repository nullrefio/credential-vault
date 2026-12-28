namespace Nullref.CredentialVault.Integrations.Licensing.Nursys;

/// <summary>Which Nursys license family a nurse license belongs to.</summary>
public enum NursysLicenseKind
{
    Rn = 1,
    Lpn = 2,
    Aprn = 3,
}

/// <summary>What a Nursys lookup needs. Plain data; it never crosses a controller (standards section 22).</summary>
public sealed record NursysLookup(string LicenseNumber, string StateCode, string LastName, NursysLicenseKind Kind, DateTime? RecordedExpiryDate, bool IsDemo);

public enum NursysOutcome
{
    Found = 1,
    NotFound = 2,
    NotConfigured = 3,
    Failed = 4,
}

public enum NursysLicenseStatus
{
    Unknown = 0,
    Active = 1,
    Inactive = 2,
    Expired = 3,
}

/// <summary>The answer to a QuickConfirm. A gateway never throws: every outcome, including an outage, is a value.</summary>
public sealed record NursysLicenseResult(
    NursysOutcome Outcome,
    NursysLicenseStatus Status = NursysLicenseStatus.Unknown,
    string? LicenseType = null,
    DateTime? ExpiryDate = null,
    bool IsMultistate = false,
    string? HomeState = null,
    bool HasDiscipline = false,
    string? DisciplineSummary = null,
    string? RawResponseHash = null,
    string? Error = null)
{
    public static NursysLicenseResult NotConfigured(string reason) => new(NursysOutcome.NotConfigured, Error: reason);

    public static NursysLicenseResult Unavailable(string error) => new(NursysOutcome.Failed, Error: error);

    public static NursysLicenseResult Missing() => new(NursysOutcome.NotFound);
}

/// <summary>One license in e-Notify: the gateway is told which licenses we watch and reports what changed.</summary>
public sealed record NursysEnrollmentRef(Guid EnrollmentId, string LicenseNumber, string StateCode, string LastName, bool IsDemo, DateTime? LastNotificationTimestamp);

public enum NursysNotificationKind
{
    StatusChanged = 1,
    Discipline = 2,
}

public sealed record NursysNotification(Guid EnrollmentId, NursysNotificationKind Kind, string Summary, DateTime OccurredTimestamp);

/// <summary>A result that can say it was not configured, so an enrolment attempt on a real deployment is visible and not an exception.</summary>
public sealed record NursysAck(bool Accepted, string? Error = null)
{
    public static NursysAck Ok() => new(true);

    public static NursysAck No(string error) => new(false, error);
}
