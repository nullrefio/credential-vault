using System.Globalization;

namespace Nullref.CredentialVault.Integrations.DocumentReading.Services;

/// <summary>
/// Reads the fields of a license, certificate or immunization record from an uploaded file. Never throws; every outcome is a value
/// (standards section 8 seams). The result is a suggestion for a person to confirm, never a verification.
/// </summary>
public interface IDocumentExtractor
{
    /// <summary>Whether a working reader would take a file for this clinician (the simulated one only for demo clinicians).</summary>
    bool Available(bool isDemo);

    Task<ExtractionResult> Extract(ExtractionRequest request);
}

/// <summary>The real adapter: text PDFs through Nullref.Docuparse and photos through OCR.</summary>
[NoLifetime]
public sealed class DocuparseDocumentExtractor : IDocumentExtractor
{
    private readonly DocumentReadingSettings _settings;
    private readonly ILogger _logger;

    public DocuparseDocumentExtractor(DocumentReadingSettings settings, ILogger logger)
    {
        _settings = settings.ThrowIfArgumentNull();
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(bool isDemo) => false;

    public Task<ExtractionResult> Extract(ExtractionRequest request)
    {
        // TODO(sim): Nullref.Docuparse for text PDFs (C:\code\Nullref.Docuparse, a CV parser with a licenses bucket) plus OCR for photos (C:\code\Textract is a candidate); add license, certificate and immunization-record field rules.
        _logger.LogInformation("Document reading is not built; {FileName} was not read.", request.FileName);
        return Task.FromResult(ExtractionResult.No("Docuparse", _settings.IsConfigured ? "Document reading is not built yet." : "Document reading is not configured."));
    }
}

/// <summary>
/// Behaves like a document reader on the demonstration's file names. It reads the name, not the file, in two shapes:
/// <c>license-TX-RN-123456-2027-08-31</c> (a state license) and <c>bls-2027-03-01</c> (a certificate or record kind and its date). Anything else is "not read".
/// It answers only for demo clinicians, so a real person's upload is never "read" by a pretend reader.
/// </summary>
[NoLifetime]
public sealed class SimulatedDocumentExtractor : IDocumentExtractor
{
    public const string ExtractorName = "Demo reader";

    private static readonly Dictionary<string, (CredentialTypeConstants Type, string SubType, string Issuer, bool DateIsExpiry)> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bls"] = (CredentialTypeConstants.LifeSupportCertificate, "BLS", "American Heart Association", true),
        ["acls"] = (CredentialTypeConstants.LifeSupportCertificate, "ACLS", "American Heart Association", true),
        ["pals"] = (CredentialTypeConstants.LifeSupportCertificate, "PALS", "American Heart Association", true),
        ["dea"] = (CredentialTypeConstants.DeaRegistration, "", "Drug Enforcement Administration", true),
        ["tb"] = (CredentialTypeConstants.TbTest, "TB (IGRA)", "", false),
        ["flu"] = (CredentialTypeConstants.Immunization, "Influenza", "", false),
        ["mmr"] = (CredentialTypeConstants.Immunization, "MMR", "", false),
        ["hepb"] = (CredentialTypeConstants.Immunization, "Hep B", "", false),
    };

    private static readonly HashSet<string> NursingSubTypes = new(StringComparer.OrdinalIgnoreCase) { "RN", "LPN", "LVN", "APRN", "CNA" };

    private readonly ILogger _logger;

    public SimulatedDocumentExtractor(ILogger logger)
    {
        _logger = logger.ThrowIfArgumentNull();
    }

    public bool Available(bool isDemo) => isDemo;

    public Task<ExtractionResult> Extract(ExtractionRequest request)
    {
        // The safety guard: a simulated reader never "reads" a real person's document.
        if (!request.IsDemo)
            return Task.FromResult(ExtractionResult.No(ExtractorName, "Document reading is not configured."));

        var name = Path.GetFileNameWithoutExtension(request.FileName ?? string.Empty);
        var parts = name.Split('-', StringSplitOptions.RemoveEmptyEntries);
        _logger.LogInformation("SIMULATED document reading of {FileName}", request.FileName);

        if (parts.Length == 7 && parts[0].Equals("license", StringComparison.OrdinalIgnoreCase) && parts[1].Length == 2 && TryDate(parts[4], parts[5], parts[6], out var expiry))
        {
            var state = parts[1].ToUpperInvariant();
            var subType = parts[2].ToUpperInvariant();
            var board = NursingSubTypes.Contains(subType) ? $"{state} Board of Nursing" : $"{state} Medical Board";
            return Task.FromResult(new ExtractionResult(true, null, ExtractorName, CredentialTypeConstants.StateLicense,
                SubType: new(subType, 0.90), Number: new(parts[3], 0.97), IssuingState: new(state, 0.98), IssuingBody: new(board, 0.84), ExpiryDate: new(expiry, 0.93)));
        }

        if (parts.Length == 4 && Kinds.TryGetValue(parts[0], out var kind) && TryDate(parts[1], parts[2], parts[3], out var date))
        {
            return Task.FromResult(new ExtractionResult(true, null, ExtractorName, kind.Type,
                SubType: kind.SubType == "" ? null : new(kind.SubType, 0.91),
                IssuingBody: kind.Issuer == "" ? null : new(kind.Issuer, 0.86),
                IssueDate: kind.DateIsExpiry ? null : new(date, 0.94),
                ExpiryDate: kind.DateIsExpiry ? new(date, 0.92) : null));
        }

        return Task.FromResult(ExtractionResult.No(ExtractorName, "Nothing could be read from this file."));
    }

    private static bool TryDate(string year, string month, string day, out string date)
    {
        date = $"{year}-{month}-{day}";
        return DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }
}

/// <summary>The one registration for <see cref="IDocumentExtractor"/>; picks the adapter per call from <c>Simulation:DocumentReading</c> and whether the clinician is a demo one.</summary>
[ScopedLifetime]
public sealed class DocumentExtractor : IDocumentExtractor
{
    private readonly SimulationSettings _simulation;
    private readonly IDocumentExtractor _real;
    private readonly IDocumentExtractor _simulated;

    public DocumentExtractor(SimulationSettings simulation, DocumentReadingSettings settings, ILoggerFactory loggerFactory)
    {
        _simulation = simulation.ThrowIfArgumentNull();
        _real = new DocuparseDocumentExtractor(settings, loggerFactory.CreateLogger<DocuparseDocumentExtractor>());
        _simulated = new SimulatedDocumentExtractor(loggerFactory.CreateLogger<SimulatedDocumentExtractor>());
    }

    private IDocumentExtractor For(bool isDemo) => _simulation.DocumentReading && isDemo ? _simulated : _real;

    public bool Available(bool isDemo) => For(isDemo).Available(isDemo);

    public Task<ExtractionResult> Extract(ExtractionRequest request) => For(request.IsDemo).Extract(request);
}
