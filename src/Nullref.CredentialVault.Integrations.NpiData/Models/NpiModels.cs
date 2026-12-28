namespace Nullref.CredentialVault.Integrations.NpiData.Models;

/// <summary>
/// The outcome of a gateway call. The gateway never throws: a network failure, a 5xx or a 429 is
/// <see cref="Succeeded"/> = false with a message, and "the NPI is not in NPPES" is a success with
/// <c>Record.Found = false</c>. Callers must treat a failure as "unknown", never as "clear".
/// </summary>
public class NpiResult<T>
{
    public bool Succeeded { get; init; }
    public T? Value { get; init; }
    public string? Error { get; init; }

    public static NpiResult<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public static NpiResult<T> Fail(string error) => new() { Succeeded = false, Error = error };
}

/// <summary>Everything NpiData holds about one NPI, in this project's own types.</summary>
public class NpiProviderRecord
{
    public string Npi { get; init; } = string.Empty;
    public bool Found { get; init; }
    public bool IsActive { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Credential { get; init; }
    public string? PrimaryTaxonomy { get; init; }
    public DateTime? DeactivationDate { get; init; }

    /// <summary>Licenses NPPES lists (self-reported; a hint, not a verification).</summary>
    public List<NpiListedLicense> ListedLicenses { get; init; } = [];

    /// <summary>State-board rows NpiData matched to those licenses.</summary>
    public List<NpiStateLicense> StateLicenses { get; init; } = [];

    /// <summary>One entry per exclusion list that names this NPI (current or not).</summary>
    public List<NpiExclusionEntry> Exclusions { get; init; } = [];

    /// <summary>NpiData's own roll-up: any loaded list currently names this NPI.</summary>
    public bool IsExcluded { get; init; }
}

public class NpiListedLicense
{
    public string? StateCode { get; init; }
    public string? Number { get; init; }
}

public class NpiStateLicense
{
    public string StateCode { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;

    /// <summary>False means "not in the board data NpiData has loaded", never "invalid".</summary>
    public bool Found { get; init; }
    public string? Board { get; init; }
    public string? LicenseType { get; init; }
    public string? Status { get; init; }
    public bool? IsCurrent { get; init; }
    public DateTime? IssueDate { get; init; }
    public DateTime? ExpirationDate { get; init; }

    /// <summary>Null when the board's flag was unreadable; never treat null as "clean".</summary>
    public bool? HasPublicDiscipline { get; init; }
    public string? DisciplineSummary { get; init; }
}

public class NpiExclusionEntry
{
    /// <summary>OIG LEIE, SAM.gov, or a state Medicaid list name.</summary>
    public string ListName { get; init; } = string.Empty;
    public bool IsCurrent { get; init; }
    public string? Detail { get; init; }
}

public class NpiChange
{
    public long Sequence { get; init; }
    public string Npi { get; init; } = string.Empty;
    public string ChangeType { get; init; } = string.Empty;
    public string? Summary { get; init; }
    public DateTime DetectedTimestamp { get; init; }
}

public class NpiChangePage
{
    public List<NpiChange> Items { get; init; } = [];
    public long NextAfterSequence { get; init; }
    public bool HasMore { get; init; }
}

/// <summary>Change types the monitoring job reacts to; others are read and ignored.</summary>
public static class NpiChangeTypes
{
    public const string ExclusionAdded = "ExclusionAdded";
    public const string ExclusionRemoved = "ExclusionRemoved";
    public const string MedicareRevoked = "MedicareRevoked";
    public const string LicenseStatusChanged = "LicenseStatusChanged";
    public const string Deactivated = "Deactivated";
    public const string NameChanged = "NameChanged";
    public const string TaxonomyChanged = "TaxonomyChanged";

    public static readonly string[] Watched =
        [ExclusionAdded, ExclusionRemoved, MedicareRevoked, LicenseStatusChanged, Deactivated, NameChanged, TaxonomyChanged];
}
