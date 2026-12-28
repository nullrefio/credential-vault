using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Services;

public interface ICompactJurisdictionService
{
    /// <summary>Every state in a licensure compact, by state code. Any signed-in user may read it: the credential editor offers the multistate toggle from it.</summary>
    [QueryMethod]
    Task<ListItemsModel<CompactJurisdictionModel>> Get();
}

[ScopedLifetime]
public class CompactJurisdictionService : ServiceBase, ICompactJurisdictionService
{
    public CompactJurisdictionService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ListItemsModel<CompactJurisdictionModel>> Get()
    {
        // A clinician adds their own license, so this is not limited to staff; it holds no personal data.
        return await _context.CompactJurisdiction
            .AsNoTracking()
            .OrderBy(x => x.StateCode)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }
}
