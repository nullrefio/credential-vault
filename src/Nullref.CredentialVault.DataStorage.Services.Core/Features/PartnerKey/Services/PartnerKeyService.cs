using System.Security.Cryptography;
using System.Text;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Services;

public interface IPartnerKeyService
{
    [QueryMethod("List")]
    Task<PartnerKeyListModel> GetList();

    /// <summary>Issues a key (Admin). The key is in the answer once; only its hash is kept.</summary>
    [CommandMethod("Issue")]
    Task<IssuedPartnerKeyModel> CreateKey(IssuePartnerKeyModel model);

    [CommandMethod("Revoke")]
    Task<PartnerKeyModel> UpdateRevocation(Guid partnerApiKeyId);

    /// <summary>
    /// Anonymous at this layer (the API checks the header): the name of the partner whose live key this is, or null. Records the use.
    /// </summary>
    Task<string?> Authenticate(string? presented, string kind);

    /// <summary>Writes the use of a key set in configuration (database keys are recorded by <see cref="Authenticate"/>).</summary>
    Task RecordUse(string partner, string kind);
}

[ScopedLifetime]
public class PartnerKeyService : ServiceBase, IPartnerKeyService
{
    public const string KeyPrefix = "cvk_";

    public PartnerKeyService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<PartnerKeyListModel> GetList()
    {
        await GetCallerStaff();
        var rows = await _context.PartnerApiKey.AsNoTracking().OrderByDescending(x => x.CreatedTimestamp).ToListAsync();
        return new PartnerKeyListModel { Items = rows.Select(x => x.ToModel()).ToList() };
    }

    public async Task<IssuedPartnerKeyModel> CreateKey(IssuePartnerKeyModel model)
    {
        await GetCallerStaff(StaffRoleConstants.Admin);
        var key = KeyPrefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(30)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var row = new DbEntity.PartnerApiKey { Name = model.Name.Trim(), KeyPrefix = key[..8], KeyHash = Hash(key) };
        _context.PartnerApiKey.Add(row);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Partner API key {Prefix} issued for {Name}.", row.KeyPrefix, row.Name);
        return new IssuedPartnerKeyModel { Details = row.ToModel(), Key = key };
    }

    public async Task<PartnerKeyModel> UpdateRevocation(Guid partnerApiKeyId)
    {
        await GetCallerStaff(StaffRoleConstants.Admin);
        var row = await _context.PartnerApiKey.FirstOrDefaultAsync(x => x.Id == partnerApiKeyId)
            ?? throw new EntityNotFoundException(nameof(_context.PartnerApiKey));
        row.RevokedTimestamp ??= _dateService.CurrentDate;
        await _context.SaveChangesAsync();
        return row.ToModel();
    }

    public async Task<string?> Authenticate(string? presented, string kind)
    {
        if (string.IsNullOrEmpty(presented) || presented.Length < Nullref.CredentialVault.Infrastructure.PartnerApiSettings.MinimumKeyLength) return null;

        var hash = Hash(presented);
        var row = await _context.PartnerApiKey.FirstOrDefaultAsync(x => x.KeyHash == hash && x.RevokedTimestamp == null);
        if (row is null) return null;

        var now = _dateService.CurrentDate;
        row.LastUsedTimestamp = now;
        _context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
        {
            Service = Integration.Services.IntegrationService.JobBoardService, Kind = kind, Outcome = IntegrationOutcomeConstants.Succeeded, Message = row.Name, OccurredTimestamp = now,
        });
        await _context.SaveChangesAsync();
        return row.Name;
    }

    public async Task RecordUse(string partner, string kind)
    {
        _context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
        {
            Service = Integration.Services.IntegrationService.JobBoardService, Kind = kind, Outcome = IntegrationOutcomeConstants.Succeeded, Message = partner, OccurredTimestamp = _dateService.CurrentDate,
        });
        await _context.SaveChangesAsync();
    }

    internal static string Hash(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
