using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;

/// <summary>One clinician row. Carries no SSN or date of birth because neither is ever stored.</summary>
[ReadOnly(true)]
public class ClinicianModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Clinician.Id))]
    public Guid ClinicianId { get; internal set; }

    [Searchable]
    [Sortable]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    public string? Npi { get; internal set; }

    [Required]
    [Searchable]
    [Sortable]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    public string LastName { get; internal set; }

    [Required]
    [Searchable]
    [Sortable]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    public string FirstName { get; internal set; }

    [Searchable]
    [Sortable]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Profession)]
    public string? Profession { get; internal set; }

    [Required]
    [Searchable]
    [Sortable]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Email)]
    public string Email { get; internal set; }

    [MaxLength(DbEntity.Clinician.MaxLengthValues.Phone)]
    public string? Phone { get; internal set; }

    [Required]
    public Guid BrandId { get; internal set; }

    [Required]
    [Sortable(MappedField = nameof(DbEntity.Brand.Name), MappedEntity = nameof(DbEntity.Brand))]
    [MaxLength(DbEntity.Brand.MaxLengthValues.Name)]
    public string Brand { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }

    /// <summary>True when the clinician has a password and can sign in.</summary>
    [Required]
    public bool HasLogin { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime CreatedTimestamp { get; internal set; }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public override string ToString() => $"{FirstName} {LastName}";
}
