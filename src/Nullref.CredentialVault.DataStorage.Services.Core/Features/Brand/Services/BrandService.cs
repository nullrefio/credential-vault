using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Services;

public interface IBrandService
{
    /// <summary>Every brand, by name. Any staff seat may read them; a clinician may not.</summary>
    [QueryMethod]
    Task<ListItemsModel<BrandModel>> Get();
}

[ScopedLifetime]
public class BrandService : ServiceBase, IBrandService
{
    public BrandService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ListItemsModel<BrandModel>> Get()
    {
        await GetCallerStaff();

        return await _context.Brand
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }
}
