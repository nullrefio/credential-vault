using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Models;

/// <summary>A key another system presents, as staff see it: never the key itself, only enough to tell keys apart.</summary>
[ReadOnly(true)]
public class PartnerKeyModel
{
    [Required]
    public Guid PartnerApiKeyId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.PartnerApiKey.MaxLengthValues.Name)]
    public string Name { get; internal set; }

    [Required]
    [MaxLength(DbEntity.PartnerApiKey.MaxLengthValues.KeyPrefix)]
    public string KeyPrefix { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime CreatedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? LastUsedTimestamp { get; internal set; }

    [LocalDateTimeRange]
    public LocalDateTime? RevokedTimestamp { get; internal set; }
}

[ReadOnly(true)]
public class PartnerKeyListModel : AbstractValidatableModel, IModel
{
    public List<PartnerKeyModel>? Items { get; internal set; }
}

public class IssuePartnerKeyModel : IValidatableObject, IModel
{
    [Required]
    [MaxLength(DbEntity.PartnerApiKey.MaxLengthValues.Name)]
    public string Name { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Trim().Length < 2)
            yield return new ValidationResult("Give the key a name so you can tell who holds it.", [nameof(Name)]);
    }
}

/// <summary>A newly issued key. <see cref="Key"/> is shown here once and never stored.</summary>
[ReadOnly(true)]
public class IssuedPartnerKeyModel : AbstractValidatableModel, IModel
{
    [Required]
    public PartnerKeyModel Details { get; internal set; }

    [Required]
    [MaxLength(80)]
    public string Key { get; internal set; }
}
