using System.Globalization;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;
using Nullref.CredentialVault.Integrations.DocumentReading.Models;
using Nullref.CredentialVault.Integrations.DocumentReading.Services;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Services;

public interface IExtractionService
{
    /// <summary>What was read from a document, or not found when it was uploaded before reading existed.</summary>
    [QueryMethod]
    Task<ExtractionModel> Find(Guid credentialDocumentId);

    /// <summary>A person confirms the values (changed or not): a credential is written, Unverified, and the document is attached to it.</summary>
    [CommandMethod("Accept")]
    Task<ExtractionModel> CreateAcceptance(AcceptExtractionModel model);

    /// <summary>A person chooses to type the values themselves.</summary>
    [CommandMethod]
    Task<ExtractionModel> Dismiss(Guid credentialDocumentId);

    /// <summary>Reads a file just uploaded and keeps what was found. Never throws: a reader that fails leaves a "not read" row.</summary>
    Task Read(DbEntity.CredentialDocument document, byte[] content);
}

/// <summary>
/// Pre-fill from uploaded documents (Part I). The reader suggests; a person confirms. <b>Nothing here verifies a credential</b>: an accepted
/// extraction is an ordinary new credential, Unverified, that staff then check against its source like any other.
/// </summary>
[ScopedLifetime]
public class ExtractionService : ServiceBase, IExtractionService
{
    private readonly IDocumentExtractor _extractor;
    private readonly ICredentialService _credentials;
    private readonly IHealthRecordAccess _health;

    public ExtractionService(IServiceConfiguration serviceConfiguration, IDocumentExtractor extractor, ICredentialService credentials, IHealthRecordAccess health)
        : base(serviceConfiguration)
    {
        _extractor = extractor.ThrowIfArgumentNull();
        _credentials = credentials.ThrowIfArgumentNull();
        _health = health.ThrowIfArgumentNull();
    }

    public async Task<ExtractionModel> Find(Guid credentialDocumentId)
    {
        var row = await Load(credentialDocumentId, tracked: false);
        await EnsureStaffOrSelf(row.ClinicianId);
        await EnsureMaySee(row);
        return row.ToModel();
    }

    public async Task Read(DbEntity.CredentialDocument document, byte[] content)
    {
        try
        {
            var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == document.ClinicianId);
            var result = await _extractor.Extract(new ExtractionRequest(document.FileName, document.ContentType, content, null, clinician.IsDemo));
            var row = new DbEntity.DocumentExtraction
            {
                CredentialDocumentId = document.Id,
                ClinicianId = document.ClinicianId,
                Extractor = result.Extractor,
                Status = result.Read ? ExtractionStatusConstants.Ready : ExtractionStatusConstants.NotRead,
                Error = result.Read ? null : Truncate(result.Error),
                Fields = result.Read ? ToFields(result) : null,
            };
            _context.DocumentExtraction.Add(row);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Reading is a convenience. A failure must never undo or hide the upload.
            _logger.LogWarning(ex, "Reading document {DocumentId} failed; the person will type the values.", document.Id);
        }
    }

    public async Task<ExtractionModel> CreateAcceptance(AcceptExtractionModel model)
    {
        model.Validate();
        var row = await Load(model.CredentialDocumentId, tracked: true);
        await EnsureStaffOrSelf(row.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);
        await EnsureMaySee(row);

        if (row.Status != ExtractionStatusConstants.Ready)
            throw ValidationFailure.For(nameof(model.CredentialDocumentId), "There is nothing read from this document to confirm.");

        var document = row.CredentialDocument;
        var isHealth = HealthRules.IsHealthType(model.Type);
        if (isHealth && !await _health.CanSeeResults(row.ClinicianId))
            throw new ForbiddenException();

        Guid credentialId;
        if (document.CredentialId is { } existing)
        {
            var updated = await _credentials.Update(new UpdateCredentialModel
            {
                CredentialId = existing, SubType = model.SubType, IssuingBody = model.IssuingBody, IssuingState = model.IssuingState, Number = model.Number,
                IssueDate = model.IssueDate, ExpiryDate = model.ExpiryDate,
            });
            credentialId = updated.CredentialId;
        }
        else
        {
            var created = await _credentials.Create(new CreateCredentialModel
            {
                ClinicianId = row.ClinicianId, Type = model.Type, SubType = model.SubType, IssuingBody = model.IssuingBody, IssuingState = model.IssuingState, Number = model.Number,
                IssueDate = model.IssueDate, ExpiryDate = model.ExpiryDate,
                // A health item read from a record carries its date as the day it was done, so the type's validity rule can work out the expiry.
                ResultDate = isHealth ? model.IssueDate : null,
            });
            credentialId = created.CredentialId;
            // Reload: the credential service saved in its own unit of work.
            document = await _context.CredentialDocument.FirstAsync(x => x.Id == model.CredentialDocumentId);
            document.CredentialId = credentialId;
        }

        row.Status = ExtractionStatusConstants.Accepted;
        row.AcceptedByUserId = _userContextService.UserId;
        row.AcceptedTimestamp = _dateService.CurrentDate;
        row.CredentialId = credentialId;
        await _context.SaveChangesAsync();
        return row.ToModel();
    }

    public async Task<ExtractionModel> Dismiss(Guid credentialDocumentId)
    {
        var row = await Load(credentialDocumentId, tracked: true);
        await EnsureStaffOrSelf(row.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);
        if (row.Status == ExtractionStatusConstants.Ready)
        {
            row.Status = ExtractionStatusConstants.Dismissed;
            await _context.SaveChangesAsync();
        }

        return row.ToModel();
    }

    // ------------------------------------------------------------------------------- helpers

    private async Task<DbEntity.DocumentExtraction> Load(Guid credentialDocumentId, bool tracked)
    {
        var query = tracked ? _context.DocumentExtraction.AsQueryable() : _context.DocumentExtraction.AsNoTracking();
        return await query.Include(x => x.CredentialDocument).FirstOrDefaultAsync(x => x.CredentialDocumentId == credentialDocumentId)
            .ThrowIfNotFoundAsync(nameof(_context.DocumentExtraction));
    }

    /// <summary>What was read from a health record is health data: only seats that may see health results see it.</summary>
    private async Task EnsureMaySee(DbEntity.DocumentExtraction row)
    {
        if (Enum.TryParse<CredentialTypeConstants>(row.Fields?.Type, out var type) && HealthRules.IsHealthType(type) && !await _health.CanSeeResults(row.ClinicianId))
            throw new ForbiddenException();
    }

    private static string? Truncate(string? text) => text is null ? null : text[..Math.Min(text.Length, DbEntity.DocumentExtraction.MaxLengthValues.Error)];

    private static DbEntity.ExtractionValue? V(ExtractedField? f)
        => f is null || string.IsNullOrWhiteSpace(f.Value) ? null : new DbEntity.ExtractionValue { Value = f.Value.Length > 200 ? f.Value[..200] : f.Value, Confidence = Math.Clamp(f.Confidence, 0, 1) };

    private static DbEntity.ExtractionFields ToFields(ExtractionResult r) => new()
    {
        Type = r.Type == CredentialTypeConstants.Unknown ? null : r.Type.ToString(),
        SubType = V(r.SubType), Number = V(r.Number), IssuingState = V(r.IssuingState), IssuingBody = V(r.IssuingBody),
        IssueDate = V(r.IssueDate), ExpiryDate = V(r.ExpiryDate), HolderName = V(r.HolderName),
    };
}
