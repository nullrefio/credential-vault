using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Models;

/// <summary>A state's place in the Nurse Licensure Compact, for the credential editor.</summary>
[ReadOnly(true)]
public class CompactJurisdictionModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.CompactJurisdiction.MaxLengthValues.StateCode)]
    public string StateCode { get; internal set; }

    [Required]
    [MaxLength(DbEntity.CompactJurisdiction.MaxLengthValues.Compact)]
    public string Compact { get; internal set; }

    [Required]
    public bool IsMember { get; internal set; }

    [Required]
    [EnumDataType(typeof(CompactImplementationConstants))]
    public CompactImplementationConstants ImplementationStatus { get; internal set; }

    [LocalDateRange]
    public LocalDate? EffectiveDate { get; internal set; }

    /// <summary>When someone last checked this row against the compact's own list.</summary>
    [Required]
    [LocalDateRange]
    public LocalDate VerifiedOn { get; internal set; }
}
