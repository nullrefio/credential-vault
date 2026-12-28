using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.CredentialVault.Integrations.Hirehub.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Models;

/// <summary>
/// What another system may know about a clinician: one word and counts. No names, numbers, issuers, files or exclusion
/// detail leave the vault this way.
/// </summary>
[ReadOnly(true)]
public class StandingModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.Npi)]
    public string Npi { get; internal set; }

    [Required]
    [EnumDataType(typeof(CredentialStanding))]
    public CredentialStanding Standing { get; internal set; }

    [Required]
    public int Total { get; internal set; }

    [Required]
    public int Verified { get; internal set; }

    [Required]
    public int Expiring { get; internal set; }

    /// <summary>Expired, rejected or flagged credentials.</summary>
    [Required]
    public int Blocked { get; internal set; }

    [Required]
    public int Unverified { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime AsOfTimestamp { get; internal set; }
}
