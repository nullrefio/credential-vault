using System.Security.Cryptography;
using System.Text;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Services;

public interface ISignatureService
{
    /// <summary>One signature record. Staff, or the clinician it is about.</summary>
    [QueryMethod("Find")]
    Task<SignatureModel> Get(Guid signatureId);

    /// <summary>The FCRA disclosure text and the clinician's signature on its current version. Staff, or the clinician themselves.</summary>
    [QueryMethod("FcraDisclosure")]
    Task<FcraDisclosureModel> GetFcraDisclosure(Guid clinicianId);

    /// <summary>The signed-in clinician signs the FCRA disclosure and authorization. Only the clinician can; staff cannot sign for them.</summary>
    [CommandMethod("SignFcraDisclosure")]
    Task<SignatureModel> CreateFcraDisclosure(SignModel model);

    /// <summary>
    /// Writes one signature row for a signing flow (a checklist, an attestation, the disclosure): validates the drawn image, hashes the content,
    /// and records who, when and from where. Used by the services that own those flows; there is no endpoint that signs arbitrary content.
    /// </summary>
    Task<DbEntity.Signature> Record(SignatureRequest request, bool signedByStaff);

    /// <summary>The clinician's latest signature on an entity type (and version, when given), or null.</summary>
    Task<DbEntity.Signature?> Latest(Guid clinicianId, string entityType, Guid? entityId = null);
}

[ScopedLifetime]
public class SignatureService : ServiceBase, ISignatureService
{
    private const int MaxImageBytes = 200_000;
    private static readonly byte[] s_pngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly IDocumentStore _store;

    public SignatureService(IServiceConfiguration serviceConfiguration, IDocumentStore store) : base(serviceConfiguration)
    {
        _store = store.ThrowIfArgumentNull();
    }

    public async Task<SignatureModel> Get(Guid signatureId)
    {
        var row = await _context.Signature.AsNoTracking().FirstOrDefaultAsync(x => x.Id == signatureId).ThrowIfNotFoundAsync(nameof(_context.Signature));
        await EnsureStaffOrSelf(row.ClinicianId);
        return row.ToModel();
    }

    public async Task<FcraDisclosureModel> GetFcraDisclosure(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);
        var signed = await Latest(clinicianId, FcraDisclosure.EntityType);
        return new FcraDisclosureModel
        {
            Title = FcraDisclosure.Title,
            Text = FcraDisclosure.Text,
            ConsentText = FcraDisclosure.ConsentText,
            Version = FcraDisclosure.Version,
            Signature = signed is { Version: FcraDisclosure.Version } ? signed.ToModel() : null,
        };
    }

    public async Task<SignatureModel> CreateFcraDisclosure(SignModel model)
    {
        model.Validate();
        var clinicianId = _userContextService.UserId;
        if (!await _context.Clinician.AnyAsync(x => x.Id == clinicianId))
            throw new ForbiddenException();

        var row = await Record(new SignatureRequest(clinicianId, FcraDisclosure.EntityType, clinicianId, FcraDisclosure.Version,
            FcraDisclosure.Text, FcraDisclosure.ConsentText, model.TypedName, model.DrawnSignaturePng), signedByStaff: false);
        return row.ToModel();
    }

    public async Task<DbEntity.Signature> Record(SignatureRequest request, bool signedByStaff)
    {
        var typed = request.TypedName.Trim();
        if (typed.Length < 2)
            throw ValidationFailure.For(nameof(SignModel.TypedName), "Type your full name to sign.");

        string? imageKey = null;
        if (!string.IsNullOrWhiteSpace(request.DrawnSignaturePng))
        {
            byte[] image;
            try
            {
                image = Convert.FromBase64String(request.DrawnSignaturePng);
            }
            catch (FormatException)
            {
                throw ValidationFailure.For(nameof(SignModel.DrawnSignaturePng), "The drawn signature could not be read. Draw it again or use your typed name.");
            }

            if (image.Length > MaxImageBytes || image.Length < s_pngHeader.Length || !image.AsSpan(0, s_pngHeader.Length).SequenceEqual(s_pngHeader))
                throw ValidationFailure.For(nameof(SignModel.DrawnSignaturePng), "The drawn signature must be a small PNG image.");

            imageKey = await _store.Save(request.ClinicianId, ".png", image);
        }

        var origin = _serviceConfiguration.Origin;
        var row = new DbEntity.Signature
        {
            ClinicianId = request.ClinicianId,
            SignerUserId = _userContextService.UserId,
            SignerIsStaff = signedByStaff,
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            Version = request.Version,
            TypedName = typed,
            ImageStorageKey = imageKey,
            ConsentText = request.ConsentText,
            ContentSha256 = Hash(request.Content, request.ConsentText),
            SignedTimestamp = _dateService.CurrentDate,
            IpAddress = origin.IpAddress,
            UserAgent = origin.UserAgent,
        };
        _context.Signature.Add(row);
        await _context.SaveChangesAsync();
        return row;
    }

    public Task<DbEntity.Signature?> Latest(Guid clinicianId, string entityType, Guid? entityId = null)
        => _context.Signature.AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId && x.EntityType == entityType && (entityId == null || x.EntityId == entityId))
            .OrderByDescending(x => x.SignedTimestamp)
            .FirstOrDefaultAsync();

    /// <summary>SHA-256 of the exact content that was shown and the consent text, as lower-case hex.</summary>
    public static string Hash(string content, string consentText)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{content}\n---\n{consentText}")));
}
