using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Utilities;

public static class Extensions
{
    public static RequirementItemModel ToModel(this DbEntity.RequirementItem item)
        => new()
        {
            RequirementItemId = item.Id,
            CredentialType = item.CredentialType,
            SubType = item.SubType,
            MustBeVerified = item.MustBeVerified,
            MustBeValidThroughAssignmentEnd = item.MustBeValidThroughAssignmentEnd,
            AcceptsCompactLicense = item.AcceptsCompactLicense,
            AcceptsDeclination = item.AcceptsDeclination,
            IsOptional = item.IsOptional,
            Notes = item.Notes,
            SortOrder = item.SortOrder,
        };

    /// <summary>Reads <c>Facility</c> and <c>RequirementItemList</c>, so a query that maps needs <see cref="WithRequirementSetIncludes"/>.</summary>
    public static RequirementSetModel ToModel(this DbEntity.RequirementSet item)
        => new()
        {
            RequirementSetId = item.Id,
            FacilityId = item.FacilityId,
            FacilityName = item.Facility?.Name,
            Name = item.Name,
            Profession = item.Profession,
            Unit = item.Unit,
            IsActive = item.IsActive,
            IsLibrary = item.FacilityId is null,
            Items = (item.RequirementItemList ?? []).OrderBy(x => x.SortOrder).Select(x => x.ToModel()).ToList(),
        };

    public static IQueryable<DbEntity.RequirementSet> WithRequirementSetIncludes(this IQueryable<DbEntity.RequirementSet> source)
        => source.Include(x => x.Facility).Include(x => x.RequirementItemList);
}
