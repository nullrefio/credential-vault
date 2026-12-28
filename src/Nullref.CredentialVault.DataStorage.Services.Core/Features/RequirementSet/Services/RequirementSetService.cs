using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Services;

public interface IRequirementSetService
{
    [QueryMethod]
    Task<PaginatedResponseModel<RequirementSetModel>> Get(RequirementSetQueryModel query);

    [QueryMethod("Find")]
    Task<RequirementSetModel> Get(Guid requirementSetId);

    [CommandMethod]
    Task<RequirementSetModel> Create(CreateRequirementSetModel model);

    [CommandMethod]
    Task<RequirementSetModel> Update(UpdateRequirementSetModel model);
}

/// <summary>
/// Requirement sets. Every active staff seat reads; Admin and Credentialer write. A facility set is a copy of a library set (or
/// written from scratch) and is independent of it afterwards.
/// </summary>
[ScopedLifetime]
public class RequirementSetService : ServiceBase, IRequirementSetService
{
    private readonly IAssignmentReadinessService _readiness;

    public RequirementSetService(IServiceConfiguration serviceConfiguration, IAssignmentReadinessService readiness) : base(serviceConfiguration)
    {
        _readiness = readiness.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<RequirementSetModel>> Get(RequirementSetQueryModel query)
    {
        query.Validate();
        await GetCallerStaff();

        var lambda = _context.RequirementSet
            .AsNoTracking()
            .WithRequirementSetIncludes()
            .WhereNotNull(query.FacilityId, value => x => x.FacilityId == value)
            .WhereNotNull(query.LibraryFilter, value => x => (x.FacilityId == null) == value)
            .WhereNotNull(query.IsActiveFilter, value => x => x.IsActive == value)
            .WhereContainsCi(query.Search?.Trim(), x => x.Name, x => x.Profession, x => x.Unit);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        return await lambda
            .Mapper(query, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(cacher);
    }

    public async Task<RequirementSetModel> Get(Guid requirementSetId)
    {
        await GetCallerStaff();

        return await _context.RequirementSet
            .AsNoTracking()
            .WithRequirementSetIncludes()
            .FirstOrDefaultAsync(x => x.Id == requirementSetId)
            .ThrowIfNotFoundAsync(nameof(_context.RequirementSet))
            .ReturnAsync(x => x.ToModel());
    }

    public async Task<RequirementSetModel> Create(CreateRequirementSetModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        if (model.FacilityId is { } facilityId)
            await _context.Facility.AnyAsync(x => x.Id == facilityId).ThrowIfNotFoundAsync(nameof(_context.Facility));

        var entity = new DbEntity.RequirementSet
        {
            FacilityId = model.FacilityId,
            Name = model.Name.Trim(),
            Profession = model.Profession,
            Unit = model.Unit,
            IsActive = true,
        };

        var order = 0;
        if (model.CopyFromRequirementSetId is { } sourceId)
        {
            var source = await _context.RequirementSet
                .AsNoTracking()
                .Include(x => x.RequirementItemList)
                .FirstOrDefaultAsync(x => x.Id == sourceId)
                .ThrowIfNotFoundAsync(nameof(_context.RequirementSet));

            entity.Profession ??= source.Profession;
            entity.Unit ??= source.Unit;
            foreach (var item in source.RequirementItemList.OrderBy(x => x.SortOrder))
            {
                entity.RequirementItemList.Add(new DbEntity.RequirementItem
                {
                    RequirementSetId = entity.Id,
                    CredentialType = item.CredentialType,
                    SubType = item.SubType,
                    MustBeVerified = item.MustBeVerified,
                    MustBeValidThroughAssignmentEnd = item.MustBeValidThroughAssignmentEnd,
                    AcceptsCompactLicense = item.AcceptsCompactLicense,
                    AcceptsDeclination = item.AcceptsDeclination,
                    IsOptional = item.IsOptional,
                    Notes = item.Notes,
                    SortOrder = order++,
                });
            }
        }

        foreach (var item in model.Items)
        {
            if (entity.RequirementItemList.Any(x => Same(x, item)))
                throw ValidationFailure.For(nameof(model.Items), "That kind of credential is already in the set you copied.");

            entity.RequirementItemList.Add(NewItem(entity.Id, item, order++));
        }

        _context.RequirementSet.Add(entity);
        await _context.SaveChangesAsync();

        return await Get(entity.Id);
    }

    public async Task<RequirementSetModel> Update(UpdateRequirementSetModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        var entity = await _context.RequirementSet
            .Include(x => x.RequirementItemList)
            .FirstOrDefaultAsync(x => x.Id == model.RequirementSetId)
            .ThrowIfNotFoundAsync(nameof(_context.RequirementSet));

        entity.Name = model.Name.Trim();
        entity.Profession = model.Profession;
        entity.Unit = model.Unit;
        entity.IsActive = model.IsActive;

        var keep = model.Items.Where(x => x.RequirementItemId is not null).Select(x => x.RequirementItemId!.Value).ToHashSet();
        if (keep.Any(id => entity.RequirementItemList.All(x => x.Id != id)))
            throw ValidationFailure.For(nameof(model.Items), "One of the lines does not belong to this set.");

        // The gaps recorded against a removed line are derived data; they go with it.
        var removed = entity.RequirementItemList.Where(x => !keep.Contains(x.Id)).ToList();
        if (removed.Count > 0)
        {
            var removedIds = removed.Select(x => x.Id).ToList();
            _context.AssignmentGap.RemoveRange(await _context.AssignmentGap.Where(x => removedIds.Contains(x.RequirementItemId)).ToListAsync());
            _context.RequirementItem.RemoveRange(removed);
        }

        var order = 0;
        foreach (var input in model.Items)
        {
            if (input.RequirementItemId is { } id)
            {
                var item = entity.RequirementItemList.First(x => x.Id == id);
                Apply(item, input);
                item.SortOrder = order++;
            }
            else
            {
                entity.RequirementItemList.Add(NewItem(entity.Id, input, order++));
            }
        }

        await _context.SaveChangesAsync();

        // Assignments that use the set now ask for something different.
        await _readiness.RecomputeForRequirementSet(entity.Id);
        return await Get(entity.Id);
    }

    private static DbEntity.RequirementItem NewItem(Guid setId, RequirementItemInputModel input, int order)
    {
        var item = new DbEntity.RequirementItem { RequirementSetId = setId, SortOrder = order };
        Apply(item, input);
        return item;
    }

    private static void Apply(DbEntity.RequirementItem item, RequirementItemInputModel input)
    {
        item.CredentialType = input.CredentialType;
        item.SubType = input.SubType;
        item.MustBeVerified = input.MustBeVerified;
        item.MustBeValidThroughAssignmentEnd = input.MustBeValidThroughAssignmentEnd;
        item.AcceptsCompactLicense = input.AcceptsCompactLicense;
        item.AcceptsDeclination = input.AcceptsDeclination;
        item.IsOptional = input.IsOptional;
        item.Notes = input.Notes;
    }

    private static bool Same(DbEntity.RequirementItem item, RequirementItemInputModel input)
        => item.CredentialType == input.CredentialType
           && string.Equals(item.SubType ?? string.Empty, input.SubType?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
}
