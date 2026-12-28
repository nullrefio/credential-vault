namespace Nullref.CredentialVault.Integrations.DocumentReading.Models;

/// <summary>A value read from a document and how sure the reader is of it (0 to 1).</summary>
public sealed record ExtractedField(string Value, double Confidence);

/// <summary>An uploaded file. <see cref="Hint"/> is the type the user said it was, when they said.</summary>
public sealed record ExtractionRequest(string FileName, string ContentType, byte[] Content, CredentialTypeConstants? Hint, bool IsDemo);

/// <summary>
/// What a reader found. <see cref="Read"/> is false when it found nothing it could stand behind (or is not set up); <see cref="Error"/> then says why in words a person can act on.
/// Dates are <c>yyyy-MM-dd</c> text so a misread date cannot throw. Extraction only suggests values: nothing here is ever a verification.
/// </summary>
public sealed record ExtractionResult(
    bool Read,
    string? Error,
    string Extractor,
    CredentialTypeConstants Type = CredentialTypeConstants.Unknown,
    ExtractedField? SubType = null,
    ExtractedField? Number = null,
    ExtractedField? IssuingState = null,
    ExtractedField? IssuingBody = null,
    ExtractedField? IssueDate = null,
    ExtractedField? ExpiryDate = null,
    ExtractedField? HolderName = null)
{
    public static ExtractionResult No(string extractor, string error) => new(false, error, extractor);
}
