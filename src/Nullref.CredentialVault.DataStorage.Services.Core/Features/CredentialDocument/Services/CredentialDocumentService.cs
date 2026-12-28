using System.Security.Cryptography;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Services;

public interface ICredentialDocumentService
{
    [QueryMethod("ForClinician")]
    Task<ListItemsModel<CredentialDocumentModel>> GetForClinician(Guid clinicianId);

    [QueryMethod("Content")]
    Task<CredentialDocumentContentModel> GetContent(Guid credentialDocumentId);

    [CommandMethod]
    Task<CredentialDocumentModel> Upload(UploadCredentialDocumentModel model);

    [CommandMethod]
    Task Delete(Guid credentialDocumentId);
}

/// <summary>
/// Credential files. Staff (Admin, Credentialer, Recruiter) manage anyone's; a clinician manages their own. The bytes go
/// to <see cref="IDocumentStore"/> and the row holds only metadata and a SHA-256.
/// </summary>
[ScopedLifetime]
public class CredentialDocumentService : ServiceBase, ICredentialDocumentService
{
    /// <summary>A cap per clinician so an account cannot be used as free file hosting.</summary>
    public const int MaxDocumentsPerClinician = 100;

    private readonly IDocumentStore _store;
    private readonly IHealthRecordAccess _health;
    private readonly IExtractionService _extraction;

    public CredentialDocumentService(IServiceConfiguration serviceConfiguration, IDocumentStore store, IHealthRecordAccess health, IExtractionService extraction)
        : base(serviceConfiguration)
    {
        _extraction = extraction.ThrowIfArgumentNull();
        _health = health.ThrowIfArgumentNull();
        _store = store.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<CredentialDocumentModel>> GetForClinician(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);

        var items = await _context.CredentialDocument
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.CreatedTimestamp)
            .ToListAsync();

        // Files that belong to a health item are for the clinician, Credentialers and Admins only; other seats do not see them listed.
        if (!await _health.CanSeeResults(clinicianId))
        {
            var healthCredentials = await HealthCredentialIds(items.Select(x => x.CredentialId).OfType<Guid>().Distinct().ToList());
            items = items.Where(x => x.CredentialId is not { } id || !healthCredentials.Contains(id)).ToList();
        }

        return items.Select(x => x.ToModel()).ToListModel(new SearchCriteriaModel());
    }

    public async Task<CredentialDocumentContentModel> GetContent(Guid credentialDocumentId)
    {
        var entity = await _context.CredentialDocument
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == credentialDocumentId)
            .ThrowIfNotFoundAsync(nameof(_context.CredentialDocument));

        await EnsureStaffOrSelf(entity.ClinicianId);

        if (entity.CredentialId is { } credentialId && (await HealthCredentialIds([credentialId])).Contains(credentialId))
        {
            if (!await _health.CanSeeResults(entity.ClinicianId))
                throw new ForbiddenException();
            await _health.Log(entity.ClinicianId, credentialId, HealthRecordAccess.DownloadDocument, entity.Id);
        }

        var bytes = await _store.Read(entity.StorageKey);
        if (bytes is null)
        {
            _logger.LogError("Document {DocumentId} has a row but no file at its storage key.", entity.Id);
            throw new EntityNotFoundException(nameof(_context.CredentialDocument));
        }

        return new CredentialDocumentContentModel
        {
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            Content = bytes,
        };
    }

    private async Task<HashSet<Guid>> HealthCredentialIds(List<Guid> credentialIds)
    {
        if (credentialIds.Count == 0) return [];
        var types = await _context.Credential.AsNoTracking()
            .Where(x => credentialIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Type })
            .ToListAsync();
        return types.Where(x => HealthRules.IsHealthType(x.Type)).Select(x => x.Id).ToHashSet();
    }

    public async Task<CredentialDocumentModel> Upload(UploadCredentialDocumentModel model)
    {
        model.Validate();
        await EnsureStaffOrSelf(model.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        await _context.Clinician
            .AnyAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        if (model.CredentialId is { } credentialId)
        {
            // The credential must belong to the same clinician, or a clinician could attach files to someone else's.
            await _context.Credential
                .AnyAsync(x => x.Id == credentialId && x.ClinicianId == model.ClinicianId && x.DeletedAt == null)
                .ThrowIfNotFoundAsync(nameof(_context.Credential));
        }

        if (await _context.CredentialDocument.CountAsync(x => x.ClinicianId == model.ClinicianId) >= MaxDocumentsPerClinician)
            throw new EntityExistsException($"A clinician can keep up to {MaxDocumentsPerClinician} documents. Delete one to add another.");

        var fileName = Path.GetFileName(model.FileName);
        var extension = CredentialDocumentRules.Extension(fileName);
        var key = await _store.Save(model.ClinicianId, extension, model.Content);

        var entity = new DbEntity.CredentialDocument
        {
            ClinicianId = model.ClinicianId,
            CredentialId = model.CredentialId,
            StorageKey = key,
            FileName = fileName,
            ContentType = string.IsNullOrWhiteSpace(model.ContentType) ? CredentialDocumentRules.DefaultContentType(extension) : model.ContentType,
            SizeBytes = model.Content.LongLength,
            Sha256 = Convert.ToHexString(SHA256.HashData(model.Content)).ToLowerInvariant(),
            UploadedByUserId = _userContextService.UserId,
        };

        try
        {
            _context.CredentialDocument.Add(entity);
            await _context.SaveChangesAsync();
        }
        catch
        {
            // No row means nothing would ever point at the file, so do not leave it behind.
            await _store.Delete(key);
            throw;
        }

        // Read it for the person to confirm (Part I). A pre-fill never blocks or fails the upload.
        await _extraction.Read(entity, model.Content);

        return entity.ToModel();
    }

    public async Task Delete(Guid credentialDocumentId)
    {
        var entity = await _context.CredentialDocument
            .FirstOrDefaultAsync(x => x.Id == credentialDocumentId)
            .ThrowIfNotFoundAsync(nameof(_context.CredentialDocument));

        await EnsureStaffOrSelf(entity.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        // A file cited as evidence for a check is part of that check's history; Restrict would refuse anyway, but a
        // clear message beats a foreign-key error.
        if (await _context.Verification.AnyAsync(x => x.EvidenceDocumentId == entity.Id)
            || await _context.ExclusionCheck.AnyAsync(x => x.EvidenceDocumentId == entity.Id))
            throw new EntityExistsException("This file is evidence for a verification and cannot be deleted.");

        _context.DeleteItem(entity);
        await _context.SaveChangesAsync();

        // Row first, file second: a leftover file is harmless, a row with no file is a broken download.
        await _store.Delete(entity.StorageKey);
    }
}
