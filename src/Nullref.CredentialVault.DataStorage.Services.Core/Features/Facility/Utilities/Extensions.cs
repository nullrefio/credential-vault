using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Utilities;

public static class Extensions
{
    /// <summary>Reads <c>RequirementSetList</c> for the count, so a query that maps needs <see cref="WithFacilityIncludes"/>.</summary>
    public static FacilityModel ToModel(this DbEntity.Facility item)
        => new()
        {
            FacilityId = item.Id,
            Name = item.Name,
            City = item.City,
            State = item.State,
            VmsKind = item.VmsKind,
            VmsFacilityCode = item.VmsFacilityCode,
            IsActive = item.IsActive,
            RequirementSetCount = item.RequirementSetList?.Count(x => x.IsActive) ?? 0,
        };

    public static IQueryable<DbEntity.Facility> WithFacilityIncludes(this IQueryable<DbEntity.Facility> source)
        => source.Include(x => x.RequirementSetList);
}
