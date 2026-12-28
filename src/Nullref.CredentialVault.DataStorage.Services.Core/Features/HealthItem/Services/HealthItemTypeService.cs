using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;

public interface IHealthItemTypeService
{
    /// <summary>Every health item type, for the credential editor and the Admin screen. Any signed-in user may read it; it holds no personal data.</summary>
    [QueryMethod]
    Task<ListItemsModel<HealthItemTypeModel>> Get();

    [CommandMethod]
    Task<HealthItemTypeModel> Update(SaveHealthItemTypeModel model);
}

[ScopedLifetime]
public class HealthItemTypeService : ServiceBase, IHealthItemTypeService
{
    public HealthItemTypeService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ListItemsModel<HealthItemTypeModel>> Get()
    {
        return await _context.HealthItemType
            .AsNoTracking()
            .OrderBy(x => x.CredentialType).ThenBy(x => x.SortOrder).ThenBy(x => x.SubType)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }

    public async Task<HealthItemTypeModel> Update(SaveHealthItemTypeModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin);

        var name = model.SubType.Trim();
        DbEntity.HealthItemType entity;
        if (model.HealthItemTypeId is { } id)
            entity = await _context.HealthItemType.FirstOrDefaultAsync(x => x.Id == id).ThrowIfNotFoundAsync(nameof(_context.HealthItemType));
        else
        {
            entity = new DbEntity.HealthItemType { SortOrder = await _context.HealthItemType.CountAsync() };
        }

        var clash = await _context.HealthItemType.AnyAsync(x =>
            x.Id != entity.Id && x.CredentialType == model.CredentialType && x.SubType.ToLower() == name.ToLower());
        if (clash)
            throw new EntityExistsException("That item is already in the list.");

        if (model.HealthItemTypeId is null)
            _context.HealthItemType.Add(entity);

        entity.CredentialType = model.CredentialType;
        entity.SubType = name;
        entity.ValidityKind = model.ValidityKind;
        entity.ValidityAmount = model.ValidityKind is HealthValidityKindConstants.Months or HealthValidityKindConstants.Days ? model.ValidityAmount : null;
        entity.SeasonEndMonth = model.ValidityKind == HealthValidityKindConstants.SeasonEnd ? model.SeasonEndMonth : null;
        entity.SeasonEndDay = model.ValidityKind == HealthValidityKindConstants.SeasonEnd ? model.SeasonEndDay : null;
        entity.AllowsDeclination = model.AllowsDeclination;
        entity.IsActive = model.IsActive;
        await _context.SaveChangesAsync();

        return entity.ToModel();
    }

    /// <summary>The validity rule for a credential's type and sub-type, or null when the agency has none for it.</summary>
    public static async Task<DbEntity.HealthItemType?> Find(DataContext context, CredentialTypeConstants type, string? subType)
    {
        if (!HealthRules.IsHealthType(type) || string.IsNullOrWhiteSpace(subType)) return null;
        var name = subType.Trim().ToLower();
        return await context.HealthItemType.AsNoTracking()
            .FirstOrDefaultAsync(x => x.IsActive && x.CredentialType == type && x.SubType.ToLower() == name);
    }
}
