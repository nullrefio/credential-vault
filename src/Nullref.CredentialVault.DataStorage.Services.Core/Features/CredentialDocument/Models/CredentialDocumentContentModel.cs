using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;

/// <summary>A file's bytes with the two facts a download needs.</summary>
[ReadOnly(true)]
public class CredentialDocumentContentModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string FileName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.ContentType)]
    public string ContentType { get; internal set; }

    [Required]
    public byte[] Content { get; internal set; }
}
