namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// What a reader found in an uploaded document, kept so a person can confirm or correct it (Part I). Pre-fill only: accepting writes an
/// Unverified credential, and nothing here ever verifies one.
/// </summary>
public class DocumentExtraction : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Extractor = 50;
        public const int Error = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed(isUnique: true)]
    public Guid CredentialDocumentId { get; set; }

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, MaxLength(MaxLengthValues.Extractor)]
    public string Extractor { get; set; } = string.Empty;

    [Required, Indexed, EnumConstraint(typeof(ExtractionStatusConstants))]
    public ExtractionStatusConstants Status { get; set; } = ExtractionStatusConstants.NotRead;

    [MaxLength(MaxLengthValues.Error)]
    public string? Error { get; set; }

    public ExtractionFields? Fields { get; set; }

    public Guid? AcceptedByUserId { get; set; }

    public DateTime? AcceptedTimestamp { get; set; }

    /// <summary>The credential the accepted values were written to.</summary>
    public Guid? CredentialId { get; set; }

    public virtual CredentialDocument CredentialDocument { get; set; } = null!;
}

[ModelIgnore]
public class ExtractionFields
{
    public string? Type { get; set; }

    public ExtractionValue? SubType { get; set; }

    public ExtractionValue? Number { get; set; }

    public ExtractionValue? IssuingState { get; set; }

    public ExtractionValue? IssuingBody { get; set; }

    public ExtractionValue? IssueDate { get; set; }

    public ExtractionValue? ExpiryDate { get; set; }

    public ExtractionValue? HolderName { get; set; }
}

[ModelIgnore]
public class ExtractionValue
{
    [MaxLength(200)]
    public string Value { get; set; } = string.Empty;

    public double Confidence { get; set; }
}
