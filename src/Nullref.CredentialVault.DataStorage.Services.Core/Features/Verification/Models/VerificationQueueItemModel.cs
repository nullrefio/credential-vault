using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

/// <summary>One credential waiting for a person (or an automated check) to verify it.</summary>
[ReadOnly(true)]
public class VerificationQueueItemModel : AbstractValidatableModel, IModel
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

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    public string? Npi { get; internal set; }

    [Required]
    [Sortable]
    [EnumDataType(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; internal set; }

    [Sortable]
    [MaxLength(DbEntity.Credential.MaxLengthValues.IssuingState)]
    public string? IssuingState { get; internal set; }

    [Searchable]
    [MaxLength(DbEntity.Credential.MaxLengthValues.Number)]
    public string? Number { get; internal set; }

    [Sortable]
    [LocalDateRange]
    public LocalDate? ExpiryDate { get; internal set; }

    public int? DaysUntilExpiry { get; internal set; }

    [Required]
    [Sortable]
    [EnumDataType(typeof(CredentialStatusConstants))]
    public CredentialStatusConstants Status { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime AddedTimestamp { get; internal set; }

    /// <summary>True when an automated source could probably check this one (an NPI and a state).</summary>
    [Required]
    public bool CanTryAutomatic { get; internal set; }
}
