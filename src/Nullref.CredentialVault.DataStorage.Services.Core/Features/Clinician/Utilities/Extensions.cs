using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Utilities;

public static class Extensions
{
    /// <summary>Reads <c>Brand</c>, so every query that maps needs <see cref="WithClinicianIncludes"/>; lazy loading is off.</summary>
    public static ClinicianModel ToModel(this DbEntity.Clinician item)
        => new()
        {
            ClinicianId = item.Id,
            Npi = item.Npi,
            FirstName = item.FirstName,
            LastName = item.LastName,
            Profession = item.Profession,
            Email = item.Email,
            Phone = item.Phone,
            BrandId = item.BrandId,
            Brand = item.Brand?.Name ?? string.Empty,
            IsActive = item.IsActive,
            HasLogin = item.PasswordHash is not null,
            CreatedTimestamp = item.CreatedTimestamp.ToLocalDateTime(),
        };

    public static IQueryable<DbEntity.Clinician> WithClinicianIncludes(this IQueryable<DbEntity.Clinician> source)
        => source.Include(x => x.Brand);

    /// <summary>Soft-deleted clinicians are invisible everywhere except the code that deletes them.</summary>
    public static IQueryable<DbEntity.Clinician> NotDeleted(this IQueryable<DbEntity.Clinician> source)
        => source.Where(x => x.DeletedAt == null);
}
