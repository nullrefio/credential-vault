using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Services;
using ExportFile = Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities.ExportFile;
using ReportRequest = Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities.ReportRequest;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Utilities;
using Nullref.CredentialVault.Infrastructure.Reports;
using System.Security.Cryptography;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services;

public interface IPacketService
{
    [QueryMethod("ForClinician")]
    Task<ListItemsModel<PacketModel>> GetForClinician(Guid clinicianId);

    [QueryMethod("AccessLog")]
    Task<ListItemsModel<PacketAccessModel>> GetAccessLog(Guid packetId);

    /// <summary>Builds a packet from verified credentials and returns the link token, once.</summary>
    [CommandMethod]
    Task<CreatedPacketModel> Create(CreatePacketModel model);

    /// <summary>Closes the link immediately. Idempotent.</summary>
    [CommandMethod]
    Task<PacketModel> Revoke(Guid packetId);

    /// <summary>
    /// Anonymous. Opens a packet by its token and logs the view. A wrong, expired or revoked token is the same
    /// <see cref="UnauthorizedException"/>, so the response never says which.
    /// </summary>
    [QueryMethod("View")]
    Task<PublicPacketModel> View(ViewPacketModel model);

    /// <summary>
    /// Anonymous. One evidence file of an open packet, and only when the packet allows evidence and the file is attached to
    /// one of its credentials. Logged. Every refusal is the same <see cref="UnauthorizedException"/>.
    /// </summary>
    [QueryMethod("Document")]
    Task<CredentialDocumentContentModel> GetDocument(DownloadPacketDocumentModel model);

    /// <summary>A packet as a PDF with a verification record per credential, for staff. Logged in the export log.</summary>
    [QueryMethod("Pdf")]
    Task<ExportFile> GetPdf(Guid packetId);

    /// <summary>
    /// Anonymous. The same PDF for the holder of a packet link. Logged as a view of the packet, with the same refusals as
    /// <see cref="View"/>.
    /// </summary>
    [QueryMethod("PublicPdf")]
    Task<ExportFile> GetPublicPdf(ViewPacketModel model);
}

/// <summary>
/// Credential packets (D8): a bundle of verified credentials opened by a facility through a private link. Facilities have no
/// accounts. The token is 256 bits and only its hash is stored; the link expires (30 days by default), can be revoked, and
/// every successful view is logged.
/// </summary>
[ScopedLifetime]
public class PacketService : ServiceBase, IPacketService
{
    private static readonly StaffRoleConstants[] Builders = [StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter];

    private readonly IDocumentStore _store;
    private readonly IReportExportService _exports;
    private readonly IPdfRenderer _pdf;
    private readonly ReportSettings _settings;

    public PacketService(IServiceConfiguration serviceConfiguration, IDocumentStore store, IReportExportService exports, IPdfRenderer pdf, ReportSettings settings)
        : base(serviceConfiguration)
    {
        _store = store.ThrowIfArgumentNull();
        _exports = exports.ThrowIfArgumentNull();
        _pdf = pdf.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<PacketModel>> GetForClinician(Guid clinicianId)
    {
        await GetCallerStaff();
        var now = _dateService.CurrentDate;

        var packets = await _context.Packet
            .AsNoTracking()
            .Include(x => x.PacketItemList)
            .Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.CreatedTimestamp)
            .ToListAsync();

        var ids = packets.Select(x => x.Id).ToList();
        var views = await _context.PacketAccess
            .AsNoTracking()
            .Where(x => ids.Contains(x.PacketId) && x.CredentialDocumentId == null)
            .GroupBy(x => x.PacketId)
            .Select(g => new { PacketId = g.Key, Count = g.Count(), Last = g.Max(x => x.AccessedTimestamp) })
            .ToDictionaryAsync(x => x.PacketId);

        return packets
            .Select(x => x.ToModel(now, views.TryGetValue(x.Id, out var v) ? v.Count : 0, views.TryGetValue(x.Id, out var l) ? l.Last : null))
            .ToListModel(new SearchCriteriaModel());
    }

    public async Task<ListItemsModel<PacketAccessModel>> GetAccessLog(Guid packetId)
    {
        await GetCallerStaff();

        await _context.Packet
            .AnyAsync(x => x.Id == packetId)
            .ThrowIfNotFoundAsync(nameof(_context.Packet));

        var rows = await _context.PacketAccess
            .AsNoTracking()
            .Where(x => x.PacketId == packetId)
            .OrderByDescending(x => x.AccessedTimestamp)
            .ToListAsync();

        var documentIds = rows.Where(x => x.CredentialDocumentId != null).Select(x => x.CredentialDocumentId!.Value).Distinct().ToList();
        var names = await _context.CredentialDocument
            .AsNoTracking()
            .Where(x => documentIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FileName);

        return rows
            .Select(x => x.ToModel(x.CredentialDocumentId is { } id && names.TryGetValue(id, out var name) ? name : null))
            .ToListModel(new SearchCriteriaModel());
    }

    public async Task<CreatedPacketModel> Create(CreatePacketModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(Builders);

        await _context.Clinician
            .AnyAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var credentials = await _context.Credential
            .Where(x => x.ClinicianId == model.ClinicianId && x.DeletedAt == null && model.CredentialIds.Contains(x.Id))
            .ToListAsync();

        if (credentials.Count != model.CredentialIds.Count)
            throw ValidationFailure.For(nameof(model.CredentialIds), "One or more credentials are not on this clinician's record.");

        if (credentials.Any(x => !Utilities.Extensions.Shareable.Contains(x.Status)))
            throw ValidationFailure.For(nameof(model.CredentialIds), "Only verified credentials that have not expired can be shared in a packet.");

        var now = _dateService.CurrentDate;
        var rawToken = SecureToken.Generate();
        var packet = new DbEntity.Packet
        {
            ClinicianId = model.ClinicianId,
            Title = model.Title.Trim(),
            RecipientNote = model.RecipientNote,
            TokenHash = SecureToken.Hash(rawToken),
            ExpiresTimestamp = now.AddDays(model.ExpiresInDays),
            CreatedByUserId = caller.Id,
            IncludeEvidence = model.IncludeEvidence,
        };

        var order = 0;
        foreach (var id in model.CredentialIds)
            packet.PacketItemList.Add(new DbEntity.PacketItem { PacketId = packet.Id, CredentialId = id, SortOrder = order++ });

        _context.Packet.Add(packet);
        await _context.SaveChangesAsync();

        return new CreatedPacketModel { Packet = packet.ToModel(now, 0, null), Token = rawToken };
    }

    public async Task<PacketModel> Revoke(Guid packetId)
    {
        await GetCallerStaff(Builders);

        var packet = await _context.Packet
            .Include(x => x.PacketItemList)
            .FirstOrDefaultAsync(x => x.Id == packetId)
            .ThrowIfNotFoundAsync(nameof(_context.Packet));

        var now = _dateService.CurrentDate;
        if (packet.RevokedTimestamp is null)
        {
            packet.RevokedTimestamp = now;
            await _context.SaveChangesAsync();
        }

        var views = await _context.PacketAccess.AsNoTracking().Where(x => x.PacketId == packetId && x.CredentialDocumentId == null).ToListAsync();
        return packet.ToModel(now, views.Count, views.Count == 0 ? null : views.Max(x => x.AccessedTimestamp));
    }

    public async Task<PublicPacketModel> View(ViewPacketModel model)
    {
        model.Validate();
        var hash = SecureToken.Hash(model.Token.Trim());
        var now = _dateService.CurrentDate;

        var packet = await _context.Packet
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.PacketItemList).ThenInclude(x => x.Credential)
            .FirstOrDefaultAsync(x => x.TokenHash == hash);

        // One failure for wrong, expired and revoked. A packet whose clinician has since been removed also closes.
        if (packet is null || packet.IsClosed(now) || packet.Clinician.DeletedAt is not null)
            throw new UnauthorizedException();

        _context.PacketAccess.Add(new DbEntity.PacketAccess
        {
            PacketId = packet.Id,
            AccessedTimestamp = now,
            IpAddress = model.IpAddress,
            UserAgent = model.UserAgent,
        });
        await _context.SaveChangesAsync();

        var credentialIds = packet.PacketItemList.Select(x => x.CredentialId).ToList();
        var latest = await _context.Verification
            .AsNoTracking()
            .Where(x => credentialIds.Contains(x.CredentialId) && x.Status == VerificationStatusConstants.Verified)
            .GroupBy(x => x.CredentialId)
            .Select(g => g.OrderByDescending(x => x.CheckedTimestamp).First())
            .ToDictionaryAsync(x => x.CredentialId);

        // Evidence only when the packet was built to allow it, and only files attached to a credential that is in the packet.
        var documents = packet.IncludeEvidence
            ? (await _context.CredentialDocument
                .AsNoTracking()
                .Where(x => x.ClinicianId == packet.ClinicianId && x.CredentialId != null && credentialIds.Contains(x.CredentialId.Value))
                .OrderBy(x => x.FileName)
                .ToListAsync())
                .ToLookup(x => x.CredentialId!.Value)
            : null;

        // Only what was put in the packet, in the order it was put there. A credential deleted since is left out, and one
        // that has since lapsed shows its real status rather than the one it had when the packet was built.
        var checklists = await _context.ChecklistAssignment.AsNoTracking().Include(x => x.ChecklistTemplate)
            .Where(x => x.CredentialId != null && credentialIds.Contains(x.CredentialId.Value) && x.SignatureId != null)
            .ToDictionaryAsync(x => x.CredentialId!.Value);
        var attestationNames = packet.PacketItemList.Where(x => x.Credential.Type == CredentialTypeConstants.CompetencyAttestation).Select(x => x.Credential.SubType).ToList();
        var attestations = await _context.AttestationTemplate.AsNoTracking().Where(x => attestationNames.Contains(x.Name)).ToDictionaryAsync(x => x.Name, x => x.Id);
        var attestationIds = attestations.Values.ToList();
        var attestationSignatures = (await _context.Signature.AsNoTracking()
            .Where(x => x.ClinicianId == packet.ClinicianId && x.EntityType == "Attestation" && attestationIds.Contains(x.EntityId)).ToListAsync())
            .GroupBy(x => x.EntityId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.SignedTimestamp).First());
        var checklistSignatureIds = checklists.Values.Select(x => x.SignatureId!.Value).ToList();
        var checklistSignatures = await _context.Signature.AsNoTracking().Where(x => checklistSignatureIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);

        var items = packet.PacketItemList
            .Where(x => x.Credential.DeletedAt is null)
            .OrderBy(x => x.SortOrder)
            .Select(x => new PublicPacketItemModel
            {
                Type = x.Credential.Type,
                IssuingBody = x.Credential.IssuingBody,
                IssuingState = x.Credential.IssuingState,
                Number = x.Credential.Number,
                ExpiryDate = x.Credential.ExpiryDate?.ToLocalDate(),
                Status = x.Credential.Status,
                VerifiedSource = latest.TryGetValue(x.CredentialId, out var v) ? v.Source : null,
                VerifiedTimestamp = latest.TryGetValue(x.CredentialId, out var t) ? t.CheckedTimestamp.ToLocalDateTime() : null,
                Documents = documents is null
                    ? []
                    : documents[x.CredentialId].Select(d => new PublicPacketDocumentModel
                    {
                        CredentialDocumentId = d.Id,
                        FileName = d.FileName,
                        ContentType = d.ContentType,
                        SizeBytes = d.SizeBytes,
                    }).ToList(),
            })
            .ToList();

        return new PublicPacketModel
        {
            Title = packet.Title,
            RecipientNote = packet.RecipientNote,
            ClinicianName = $"{packet.Clinician.FirstName} {packet.Clinician.LastName}".Trim(),
            Npi = packet.Clinician.Npi,
            Profession = packet.Clinician.Profession,
            ExpiresTimestamp = packet.ExpiresTimestamp.ToLocalDateTime(),
            AsOfTimestamp = now.ToLocalDateTime(),
            IncludeEvidence = packet.IncludeEvidence,
            Items = items,
        };
    }

    public async Task<CredentialDocumentContentModel> GetDocument(DownloadPacketDocumentModel model)
    {
        model.Validate();
        var hash = SecureToken.Hash(model.Token.Trim());
        var now = _dateService.CurrentDate;

        var packet = await _context.Packet
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.PacketItemList)
            .FirstOrDefaultAsync(x => x.TokenHash == hash);

        if (packet is null || packet.IsClosed(now) || packet.Clinician.DeletedAt is not null || !packet.IncludeEvidence)
            throw new UnauthorizedException();

        var credentialIds = packet.PacketItemList.Select(x => x.CredentialId).ToList();
        var document = await _context.CredentialDocument
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == model.CredentialDocumentId
                                      && x.ClinicianId == packet.ClinicianId
                                      && x.CredentialId != null
                                      && credentialIds.Contains(x.CredentialId.Value));
        if (document is null)
            throw new UnauthorizedException();

        var bytes = await _store.Read(document.StorageKey);
        if (bytes is null)
            throw new EntityNotFoundException(nameof(_context.CredentialDocument));

        _context.PacketAccess.Add(new DbEntity.PacketAccess
        {
            PacketId = packet.Id,
            AccessedTimestamp = now,
            IpAddress = model.IpAddress,
            UserAgent = model.UserAgent,
            CredentialDocumentId = document.Id,
        });
        await _context.SaveChangesAsync();

        return new CredentialDocumentContentModel
        {
            FileName = document.FileName,
            ContentType = document.ContentType,
            Content = bytes,
        };
    }

    public async Task<ExportFile> GetPdf(Guid packetId)
    {
        var caller = await GetCallerStaff();
        var now = _dateService.CurrentDate;

        var packet = await _context.Packet
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.PacketItemList).ThenInclude(x => x.Credential)
            .FirstOrDefaultAsync(x => x.Id == packetId)
            .ThrowIfNotFoundAsync(nameof(_context.Packet));

        var document = await BuildPdfDocument(packet, now);
        return await _exports.Produce(caller, document, new ReportRequest("packet", ReportFormatConstants.Pdf, FileBase(packet), $"{{\"packetId\":\"{packet.Id}\"}}"));
    }

    public async Task<ExportFile> GetPublicPdf(ViewPacketModel model)
    {
        model.Validate();
        var hash = SecureToken.Hash(model.Token.Trim());
        var now = _dateService.CurrentDate;

        var packet = await _context.Packet
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.PacketItemList).ThenInclude(x => x.Credential)
            .FirstOrDefaultAsync(x => x.TokenHash == hash);

        if (packet is null || packet.IsClosed(now) || packet.Clinician.DeletedAt is not null)
            throw new UnauthorizedException();

        var document = await BuildPdfDocument(packet, now);
        document.AgencyName = _settings.AgencyName;
        document.GeneratedBy = "Credential packet link";
        document.GeneratedAtUtc = now;
        var bytes = _pdf.Render(document);

        _context.PacketAccess.Add(new DbEntity.PacketAccess
        {
            PacketId = packet.Id,
            AccessedTimestamp = now,
            IpAddress = model.IpAddress,
            UserAgent = model.UserAgent,
        });
        await _context.SaveChangesAsync();

        return new ExportFile(bytes, $"{FileBase(packet)}.pdf", "application/pdf", Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    private static string FileBase(DbEntity.Packet packet)
        => $"packet-{packet.Clinician.LastName}-{packet.CreatedTimestamp:yyyy-MM-dd}".Replace(' ', '-');

    private async Task<ReportDocument> BuildPdfDocument(DbEntity.Packet packet, DateTime now)
    {
        var credentialIds = packet.PacketItemList.Select(x => x.CredentialId).ToList();
        var latest = await _context.Verification
            .AsNoTracking()
            .Include(x => x.EvidenceDocument)
            .Where(x => credentialIds.Contains(x.CredentialId) && x.Status == VerificationStatusConstants.Verified)
            .GroupBy(x => x.CredentialId)
            .Select(g => g.OrderByDescending(x => x.CheckedTimestamp).First())
            .ToDictionaryAsync(x => x.CredentialId);

        var checklists = await _context.ChecklistAssignment.AsNoTracking().Include(x => x.ChecklistTemplate)
            .Where(x => x.CredentialId != null && credentialIds.Contains(x.CredentialId.Value) && x.SignatureId != null)
            .ToDictionaryAsync(x => x.CredentialId!.Value);
        var attestationNames = packet.PacketItemList.Where(x => x.Credential.Type == CredentialTypeConstants.CompetencyAttestation).Select(x => x.Credential.SubType).ToList();
        var attestations = await _context.AttestationTemplate.AsNoTracking().Where(x => attestationNames.Contains(x.Name)).ToDictionaryAsync(x => x.Name, x => x.Id);
        var attestationIds = attestations.Values.ToList();
        var attestationSignatures = (await _context.Signature.AsNoTracking()
            .Where(x => x.ClinicianId == packet.ClinicianId && x.EntityType == "Attestation" && attestationIds.Contains(x.EntityId)).ToListAsync())
            .GroupBy(x => x.EntityId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.SignedTimestamp).First());
        var checklistSignatureIds = checklists.Values.Select(x => x.SignatureId!.Value).ToList();
        var checklistSignatures = await _context.Signature.AsNoTracking().Where(x => checklistSignatureIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);

        var items = packet.PacketItemList
            .Where(x => x.Credential.DeletedAt is null)
            .OrderBy(x => x.SortOrder)
            .Select(x =>
            {
                latest.TryGetValue(x.CredentialId, out var v);
                IReadOnlyList<string>? summary = null;
                DbEntity.Signature? signature = null;
                if (checklists.TryGetValue(x.CredentialId, out var checklist) && checklistSignatures.TryGetValue(checklist.SignatureId!.Value, out signature))
                    summary = ChecklistRules.SectionSummary(checklist.ChecklistTemplate.Content!, checklist.Answers ?? new DbEntity.ChecklistAnswers());
                else if (x.Credential.Type == CredentialTypeConstants.CompetencyAttestation && attestations.TryGetValue(x.Credential.SubType ?? string.Empty, out var templateId))
                    attestationSignatures.TryGetValue(templateId, out signature);
                return new PacketCertificate(
                    x.Credential.Type, x.Credential.IssuingBody, x.Credential.IssuingState, x.Credential.Number,
                    x.Credential.ExpiryDate?.ToLocalDate(), x.Credential.Status,
                    v?.Source, v?.CheckedTimestamp.ToLocalDateTime(), v is not null && v.CheckedByUserId is null,
                    v?.EvidenceDocument?.Sha256 ?? v?.RawResponseHash,
                    summary, signature is null ? null : new PacketSignature(signature.TypedName, signature.SignedTimestamp.ToLocalDateTime(), signature.ContentSha256));
            })
            .ToList();

        return PacketPdf.ToDocument(
            packet.Title, $"{packet.Clinician.FirstName} {packet.Clinician.LastName}".Trim(), packet.Clinician.Npi, packet.RecipientNote,
            packet.ExpiresTimestamp.ToLocalDateTime(), now.ToLocalDateTime(), items);
    }
}
