using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Models;
using Nullref.CredentialVault.Integrations.Hirehub.Models;
using Nullref.CredentialVault.Integrations.Hirehub.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Services;

public interface IStandingService
{
    /// <summary>
    /// Anonymous at this layer: the API gates it with a partner API key. Unknown, inactive and removed clinicians are the same
    /// <see cref="EntityNotFoundException"/>.
    /// </summary>
    [QueryMethod("ByNpi")]
    Task<StandingModel> GetByNpi(string npi);
}

/// <summary>
/// A clinician's standing looked up by NPI, for other systems (the job board "Verified by Credential Vault" badge). It reuses
/// the roll-up the HireHub integration shows, so every consumer gets the same answer.
/// </summary>
/// <remarks>
/// An NPI is not unique here (the same clinician can sit under two brands). When several active records share one, the
/// worst standing wins: a hiring decision should never read a better answer than the vault holds.
/// </remarks>
[ScopedLifetime]
public class StandingService : ServiceBase, IStandingService
{
    private readonly ICredentialSummaryService _summaries;

    public StandingService(IServiceConfiguration serviceConfiguration, ICredentialSummaryService summaries) : base(serviceConfiguration)
    {
        _summaries = summaries.ThrowIfArgumentNull();
    }

    public async Task<StandingModel> GetByNpi(string npi)
    {
        npi = (npi ?? string.Empty).Trim();
        if (!NpiNumber.IsValid(npi))
            throw ValidationFailure.For(nameof(npi), "That is not a valid NPI.");

        var ids = await _context.Clinician
            .AsNoTracking()
            .Where(x => x.Npi == npi && x.IsActive && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync();

        var summaries = await _summaries.Get(ids);
        var worst = summaries.OrderByDescending(x => Severity(x.Standing)).FirstOrDefault();
        if (worst is null)
            throw new EntityNotFoundException(nameof(_context.Clinician));

        return new StandingModel
        {
            Npi = npi,
            Standing = worst.Standing,
            Total = worst.Total,
            Verified = worst.Verified,
            Expiring = worst.Expiring,
            Blocked = worst.Blocked,
            Unverified = worst.Unverified,
            AsOfTimestamp = worst.AsOfUtc.ToLocalDateTime(),
        };
    }

    // The enum's numbers are not an order of seriousness (Incomplete is 0), so rank explicitly.
    private static int Severity(CredentialStanding standing) => standing switch
    {
        CredentialStanding.Blocked => 3,
        CredentialStanding.Incomplete => 2,
        CredentialStanding.Expiring => 1,
        _ => 0,
    };
}
