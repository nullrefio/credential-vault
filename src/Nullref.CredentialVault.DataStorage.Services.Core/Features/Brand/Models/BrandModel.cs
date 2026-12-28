using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Models;

/// <summary>A staffing brand a clinician belongs to. Read-only: brands are not managed through the API in the proof of concept.</summary>
[ReadOnly(true)]
public class BrandModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Brand.Id))]
    public Guid BrandId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Brand.MaxLengthValues.Name)]
    [Sortable(MappedField = nameof(DbEntity.Brand.Name))]
    public string Name { get; internal set; }

    [Required]
    public bool IsActive { get; internal set; }
}
