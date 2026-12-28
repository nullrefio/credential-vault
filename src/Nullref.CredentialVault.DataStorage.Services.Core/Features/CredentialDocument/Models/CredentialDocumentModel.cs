using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;

/// <summary>Metadata for one stored file. The bytes are fetched separately, one at a time.</summary>
[ReadOnly(true)]
public class CredentialDocumentModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid CredentialDocumentId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    public Guid? CredentialId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    public string FileName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.ContentType)]
    public string ContentType { get; internal set; }

    [Required]
    public long SizeBytes { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime UploadedTimestamp { get; internal set; }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public override string ToString() => FileName;
}
