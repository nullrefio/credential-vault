using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;

/// <summary>
/// An upload: the bytes plus the facts the row needs. Bytes travel as a <c>byte[]</c> so the service layer has no
/// ASP.NET Core dependency; the controller's request-size limit stops it buffering something enormous.
/// </summary>
public class UploadCredentialDocumentModel : IValidatableObject, IModel
{
    [Required]
    public Guid ClinicianId { get; set; }

    /// <summary>The credential this file supports, if any.</summary>
    public Guid? CredentialId { get; set; }

    [Required]
    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.FileName)]
    [AutoTrim]
    public string FileName { get; set; }

    [MaxLength(DbEntity.CredentialDocument.MaxLengthValues.ContentType)]
    [AutoTrim]
    public string? ContentType { get; set; }

    [Required]
    public byte[] Content { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Content is null || Content.Length == 0)
            yield return new ValidationResult("The uploaded file is empty.", [nameof(Content)]);
        else if (Content.Length > CredentialDocumentRules.MaxBytes)
            yield return new ValidationResult(CredentialDocumentRules.MaxSizeMessage, [nameof(Content)]);

        if (!CredentialDocumentRules.IsAllowedFileName(FileName))
            yield return new ValidationResult(CredentialDocumentRules.AllowedExtensionsMessage, [nameof(FileName)]);
    }
}

/// <summary>What a stored file is allowed to be: what a credentialing packet actually arrives as.</summary>
public static class CredentialDocumentRules
{
    public const int MaxBytes = 10 * 1024 * 1024;

    public static readonly string[] AllowedExtensions = [".pdf", ".png", ".jpg", ".jpeg", ".heic", ".tif", ".tiff"];

    public static string AllowedExtensionsMessage => $"A document must be one of: {string.Join(", ", AllowedExtensions)}.";

    public static string MaxSizeMessage => $"A document may be at most {MaxBytes / (1024 * 1024)} MB.";

    public static string Extension(string? fileName)
        => string.IsNullOrWhiteSpace(fileName) ? string.Empty : Path.GetExtension(fileName).ToLowerInvariant();

    public static bool IsAllowedFileName(string? fileName) => AllowedExtensions.Contains(Extension(fileName));

    public static string DefaultContentType(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".heic" => "image/heic",
        ".tif" or ".tiff" => "image/tiff",
        _ => "application/octet-stream",
    };
}
