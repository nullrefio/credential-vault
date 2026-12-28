using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Models;

/// <summary>How far back to look, for a file asked for through the API (the day is counted back from today, UTC).</summary>
public class ClinicianFileAsOfModel : IValidatableObject, IModel
{
    /// <summary>0 is today. 30 is the end of the day a month ago.</summary>
    [Required, Range(0, 3650)]
    public int DaysAgo { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

/// <summary>Which clinician's file, as it stood at the end of which day.</summary>
public class ClinicianFileQueryModel : ClinicianFileAsOfModel
{
    [Required]
    public Guid ClinicianId { get; set; }
}

/// <summary>One check on a credential, as the file records it.</summary>
[ReadOnly(true)]
public class FileVerificationModel : AbstractValidatableModel, IModel
{
    [Required, EnumDataType(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants Source { get; internal set; }

    [Required, EnumDataType(typeof(VerificationStatusConstants))]
    public VerificationStatusConstants Status { get; internal set; }

    [Required, LocalDateTimeRange]
    public LocalDateTime CheckedTimestamp { get; internal set; }

    /// <summary>The person's name, or <c>Automatic</c> for a check no person made.</summary>
    [Required, MaxLength(DbEntity.StaffUser.MaxLengthValues.DisplayName)]
    public string CheckedBy { get; internal set; } = string.Empty;

    [MaxLength(2000)]
    public string? Notes { get; internal set; }

    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string? EvidenceFileName { get; internal set; }

    [MaxLength(64)]
    public string? EvidenceSha256 { get; internal set; }
}

/// <summary>A file held against a credential (or the clinician) by that day.</summary>
[ReadOnly(true)]
public class FileDocumentModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string FileName { get; internal set; } = string.Empty;

    [Required, MaxLength(64)]
    public string Sha256 { get; internal set; } = string.Empty;

    [Required, LocalDateTimeRange]
    public LocalDateTime UploadedTimestamp { get; internal set; }
}

/// <summary>One credential as it stood on the day: its details, its status, and every check up to then.</summary>
[ReadOnly(true)]
public class FileCredentialModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid CredentialId { get; internal set; }

    [Required, EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; internal set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.SubType)]
    public string? SubType { get; internal set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingBody)]
    public string? IssuingBody { get; internal set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    public string? IssuingState { get; internal set; }

    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    public string? Number { get; internal set; }

    [LocalDateRange]
    public LocalDate? IssueDate { get; internal set; }

    [LocalDateRange]
    public LocalDate? ExpiryDate { get; internal set; }

    /// <summary>Worked out for that day from the checks then on record and the expiry then recorded.</summary>
    [Required, EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; internal set; }

    /// <summary>False for a credential that was on file before edits were recorded: its details are today's.</summary>
    [Required]
    public bool DetailsFromHistory { get; internal set; }

    public List<FileVerificationModel> Verifications { get; internal set; } = [];

    public List<FileDocumentModel> Documents { get; internal set; } = [];
}

/// <summary>An exclusion check run on or before the day.</summary>
[ReadOnly(true)]
public class FileExclusionModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(DbEntity.ExclusionCheck.MaxLengthValues.ListName)]
    public string ListName { get; internal set; } = string.Empty;

    [Required, EnumDataType(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants Source { get; internal set; }

    [Required, EnumDataType(typeof(ExclusionOutcomeConstants))]
    public ExclusionOutcomeConstants Outcome { get; internal set; }

    [Required, LocalDateTimeRange]
    public LocalDateTime CheckedTimestamp { get; internal set; }

    [Required, MaxLength(DbEntity.StaffUser.MaxLengthValues.DisplayName)]
    public string CheckedBy { get; internal set; } = string.Empty;

    [MaxLength(2000)]
    public string? Detail { get; internal set; }
}

/// <summary>A reference request and whether an answer had come back by the day.</summary>
[ReadOnly(true)]
public class FileReferenceModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(DbEntity.ReferenceRequest.MaxLengthValues.RefereeName)]
    public string RefereeName { get; internal set; } = string.Empty;

    [Required, LocalDateTimeRange]
    public LocalDateTime RequestedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? RespondedTimestamp { get; internal set; }
}

/// <summary>A clinician's whole file as it stood at the end of a day, rebuilt from the append-only history.</summary>
[ReadOnly(true)]
public class ClinicianFileModel : AbstractValidatableModel, IModel
{
    [Required, LocalDateRange]
    public LocalDate AsOf { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required, MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName + DbEntity.Clinician.MaxLengthValues.LastName + 1)]
    public string ClinicianName { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    public string? Npi { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Profession)]
    public string? Profession { get; internal set; }

    public List<FileCredentialModel> Credentials { get; internal set; } = [];

    public List<FileExclusionModel> ExclusionChecks { get; internal set; } = [];

    public List<FileReferenceModel> References { get; internal set; } = [];
}
