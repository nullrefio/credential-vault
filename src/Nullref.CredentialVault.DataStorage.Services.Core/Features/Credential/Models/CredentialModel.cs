using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;

/// <summary>One tracked credential with its current, derived status.</summary>
[ReadOnly(true)]
public class CredentialModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Credential.Id))]
    public Guid CredentialId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [Searchable]
    [Sortable(MappedField = nameof(DbEntity.Clinician.LastName), MappedEntity = nameof(DbEntity.Clinician))]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    public string ClinicianLastName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    public string ClinicianFirstName { get; internal set; }

    [Required]
    [Sortable]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; internal set; }

    [Searchable]
    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingBody)]
    public string? IssuingBody { get; internal set; }

    [Sortable]
    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    public string? IssuingState { get; internal set; }

    [Searchable]
    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    public string? Number { get; internal set; }

    /// <summary>The kind within the type, for example ACLS or MMR.</summary>
    [MaxLength(DbEntity.Credential.MaxLengthValues.SubType)]
    public string? SubType { get; internal set; }

    /// <summary>Where the latest check came from (for example Nursys), so the grid can say "Verified · Nursys". Null when never checked.</summary>
    [EnumDataType(typeof(VerificationSourceConstants))]
    public VerificationSourceConstants? LatestCheckSource { get; internal set; }

    /// <summary>The outcome of a health item. Hidden (null) from seats that may not see health records; see <see cref="IsRestricted"/>.</summary>
    [EnumDataType(typeof(HealthResultConstants))]
    public HealthResultConstants? Result { get; internal set; }

    [LocalDateRange]
    public LocalDate? ResultDate { get; internal set; }

    /// <summary>True when this is a health item and the caller may only see that it is on file: the result, date, number, issuer and files are withheld.</summary>
    [Required]
    public bool IsRestricted { get; internal set; }

    /// <summary>A Nurse Licensure Compact license, honoured in the other compact states.</summary>
    [Required]
    public bool IsMultistate { get; internal set; }

    /// <summary>The compact state that issued it, when multistate.</summary>
    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    public string? CompactJurisdiction { get; internal set; }

    [LocalDateRange]
    public LocalDate? IssueDate { get; internal set; }

    [Sortable]
    [LocalDateRange]
    public LocalDate? ExpiryDate { get; internal set; }

    [Required]
    [Sortable]
    [EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime StatusTimestamp { get; internal set; }

    /// <summary>Whole days to expiry; negative once past. Null with no expiry date.</summary>
    public int? DaysUntilExpiry { get; internal set; }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public override string ToString() => $"{Type}: {Number}";
}
