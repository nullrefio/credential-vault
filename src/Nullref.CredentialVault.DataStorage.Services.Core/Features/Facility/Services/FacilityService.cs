using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Services;

public interface IFacilityService
{
    [QueryMethod]
    Task<PaginatedResponseModel<FacilityModel>> Get(FacilityQueryModel query);

    [QueryMethod("Find")]
    Task<FacilityModel> Get(Guid facilityId);

    [CommandMethod]
    Task<FacilityModel> Create(CreateFacilityModel model);

    [CommandMethod]
    Task<FacilityModel> Update(UpdateFacilityModel model);
}

/// <summary>
/// Facilities. Every active staff seat reads; Admin and Credentialer write. A facility is never deleted, only made inactive,
/// because assignments cite it.
/// </summary>
[ScopedLifetime]
public class FacilityService : ServiceBase, IFacilityService
{
    public FacilityService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<PaginatedResponseModel<FacilityModel>> Get(FacilityQueryModel query)
    {
        query.Validate();
        await GetCallerStaff();

        var lambda = _context.Facility
            .AsNoTracking()
            .WithFacilityIncludes()
            .WhereNotNull(query.IsActiveFilter, value => x => x.IsActive == value)
            .WhereContainsCi(query.Search?.Trim(), x => x.Name, x => x.City, x => x.State);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        return await lambda
            .Mapper(query, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(cacher);
    }

    public async Task<FacilityModel> Get(Guid facilityId)
    {
        await GetCallerStaff();

        return await _context.Facility
            .AsNoTracking()
            .WithFacilityIncludes()
            .FirstOrDefaultAsync(x => x.Id == facilityId)
            .ThrowIfNotFoundAsync(nameof(_context.Facility))
            .ReturnAsync(x => x.ToModel());
    }

    public async Task<FacilityModel> Create(CreateFacilityModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        var state = model.State.Trim().ToUpperInvariant();
        if (await _context.Facility.AnyAsync(x => x.Name == model.Name && x.State == state))
            throw new EntityExistsException("A facility with that name is already on file in that state.");

        var entity = new DbEntity.Facility
        {
            Name = model.Name.Trim(),
            City = model.City,
            State = state,
            VmsKind = model.VmsKind,
            VmsFacilityCode = model.VmsFacilityCode,
            IsActive = true,
        };
        _context.Facility.Add(entity);
        await _context.SaveChangesAsync();

        return await Get(entity.Id);
    }

    public async Task<FacilityModel> Update(UpdateFacilityModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer);

        var entity = await _context.Facility
            .FirstOrDefaultAsync(x => x.Id == model.FacilityId)
            .ThrowIfNotFoundAsync(nameof(_context.Facility));

        var state = model.State.Trim().ToUpperInvariant();
        if (await _context.Facility.AnyAsync(x => x.Id != entity.Id && x.Name == model.Name && x.State == state))
            throw new EntityExistsException("A facility with that name is already on file in that state.");

        entity.Name = model.Name.Trim();
        entity.City = model.City;
        entity.State = state;
        entity.VmsKind = model.VmsKind;
        entity.VmsFacilityCode = model.VmsFacilityCode;
        entity.IsActive = model.IsActive;
        await _context.SaveChangesAsync();

        return await Get(entity.Id);
    }
}
