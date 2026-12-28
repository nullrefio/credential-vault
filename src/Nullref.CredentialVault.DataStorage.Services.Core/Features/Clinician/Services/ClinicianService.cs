using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Utilities;
using Nullref.CredentialVault.Integrations.NpiData.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Services;

public interface IClinicianService
{
    [QueryMethod]
    Task<PaginatedResponseModel<ClinicianModel>> Get(ClinicianListQueryModel query);

    [QueryMethod("Find")]
    Task<ClinicianModel> Get(Guid clinicianId);

    /// <summary>The calling clinician's own record.</summary>
    [QueryMethod("Me")]
    Task<ClinicianModel> GetMe();

    [CommandMethod]
    Task<ClinicianModel> Create(CreateClinicianModel model);

    [CommandMethod]
    Task<ClinicianModel> Update(UpdateClinicianModel model);

    [CommandMethod]
    Task Delete(Guid clinicianId);
}

/// <summary>
/// Clinicians. Staff (Admin, Credentialer, Recruiter) write; every active staff seat reads; a clinician reads only
/// themselves. Deleting is soft (<c>DeletedAt</c>) because credentials and verifications are historical facts.
/// </summary>
[ScopedLifetime]
public class ClinicianService : ServiceBase, IClinicianService
{
    private readonly INpiDataGateway _npiData;
    private readonly ExclusionCheckService _exclusions;

    public ClinicianService(IServiceConfiguration serviceConfiguration, INpiDataGateway npiData, ExclusionCheckService exclusions)
        : base(serviceConfiguration)
    {
        _npiData = npiData.ThrowIfArgumentNull();
        _exclusions = exclusions.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<ClinicianModel>> Get(ClinicianListQueryModel query)
    {
        query.Validate();
        await GetCallerStaff();

        var lambda = _context.Clinician
            .AsNoTracking()
            .NotDeleted()
            .WithClinicianIncludes()
            .WhereAnyMatch(query.BrandFilter, x => x.BrandId)
            .WhereNotNull(query.IsActiveFilter, value => x => x.IsActive == value)
            .WhereContainsCi(query.Search?.Trim(), x => x.FirstName, x => x.LastName, x => x.Email, x => x.Npi, x => x.Profession);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        return await lambda
            .Mapper(query, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(cacher);
    }

    public async Task<ClinicianModel> Get(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);

        return await _context.Clinician
            .AsNoTracking()
            .NotDeleted()
            .WithClinicianIncludes()
            .FirstOrDefaultAsync(x => x.Id == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician))
            .ReturnAsync(x => x.ToModel());
    }

    public Task<ClinicianModel> GetMe() => Get(_userContextService.UserId);

    public async Task<ClinicianModel> Create(CreateClinicianModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        var email = model.Email.Trim().ToLowerInvariant();
        var npi = model.Npi;

        if (await _context.Clinician.AnyAsync(x => x.Email == email) || await _context.StaffUser.AnyAsync(x => x.Email == email))
            throw new EntityExistsException("An account with that email already exists.");

        if (npi is not null && await _context.Clinician.AnyAsync(x => x.Npi == npi && x.DeletedAt == null))
            throw new EntityExistsException("A clinician with that NPI already exists.");

        await _context.Brand
            .AnyAsync(x => x.Id == model.BrandId && x.IsActive)
            .ThrowIfNotFoundAsync(nameof(_context.Brand));

        // Best effort and never fatal: an NpiData outage means "type the name yourself", not "cannot add".
        var record = npi is null ? null : (await _npiData.GetRecord(npi)).Value;
        if (record is { Found: false }) record = null;

        var firstName = FirstNonBlank(model.FirstName, record?.FirstName);
        var lastName = FirstNonBlank(model.LastName, record?.LastName);
        if (firstName is null) throw ValidationFailure.For(nameof(model.FirstName), "A first name is required; NpiData could not supply one.");
        if (lastName is null) throw ValidationFailure.For(nameof(model.LastName), "A last name is required; NpiData could not supply one.");

        var entity = new DbEntity.Clinician
        {
            Npi = npi,
            FirstName = firstName,
            LastName = lastName,
            Profession = FirstNonBlank(model.Profession, record?.Credential, record?.PrimaryTaxonomy),
            Email = email,
            Phone = FirstNonBlank(model.Phone),
            BrandId = model.BrandId,
            IsActive = true,
        };
        _context.Clinician.Add(entity);

        // Licenses NPPES lists become Unverified state-license credentials. They are what a provider claimed,
        // not something anyone has checked.
        if (record is not null)
        {
            foreach (var listed in record.ListedLicenses
                .Where(x => !string.IsNullOrWhiteSpace(x.Number))
                .DistinctBy(x => (x.StateCode?.ToUpperInvariant(), x.Number!.Trim().ToUpperInvariant())))
            {
                _context.Credential.Add(new DbEntity.Credential
                {
                    ClinicianId = entity.Id,
                    Type = CredentialTypeConstants.StateLicense,
                    IssuingState = string.IsNullOrWhiteSpace(listed.StateCode) ? null : Truncate(listed.StateCode.Trim().ToUpperInvariant(), DbEntity.Credential.MaxLengthValues.IssuingState),
                    IssuingBody = string.IsNullOrWhiteSpace(listed.StateCode) ? null : $"{listed.StateCode.Trim().ToUpperInvariant()} licensing board",
                    Number = Truncate(listed.Number!.Trim(), DbEntity.Credential.MaxLengthValues.Number),
                    Status = CredentialStatusConstants.Unverified,
                    StatusTimestamp = _dateService.CurrentDate,
                });
            }
        }

        await _context.SaveChangesAsync();

        // First exclusion check on creation. Best effort: a failure here must not undo the clinician, and an NpiData
        // outage simply leaves the check for the monitoring job or an on-demand run.
        try
        {
            await _exclusions.RunFor(entity.Id, checkedByUserId: null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "First exclusion check failed for new clinician {ClinicianId}", entity.Id);
        }

        return await Get(entity.Id);
    }

    public async Task<ClinicianModel> Update(UpdateClinicianModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        var entity = await _context.Clinician
            .NotDeleted()
            .FirstOrDefaultAsync(x => x.Id == model.ClinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var email = model.Email.Trim().ToLowerInvariant();
        var npi = model.Npi;

        if (await _context.Clinician.AnyAsync(x => x.Email == email && x.Id != entity.Id)
            || await _context.StaffUser.AnyAsync(x => x.Email == email))
            throw new EntityExistsException("An account with that email already exists.");

        if (npi is not null && await _context.Clinician.AnyAsync(x => x.Npi == npi && x.Id != entity.Id && x.DeletedAt == null))
            throw new EntityExistsException("A clinician with that NPI already exists.");

        await _context.Brand
            .AnyAsync(x => x.Id == model.BrandId)
            .ThrowIfNotFoundAsync(nameof(_context.Brand));

        entity.Npi = npi;
        entity.FirstName = model.FirstName.Trim();
        entity.LastName = model.LastName.Trim();
        entity.Profession = FirstNonBlank(model.Profession);
        entity.Email = email;
        entity.Phone = FirstNonBlank(model.Phone);
        entity.BrandId = model.BrandId;
        entity.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        return await Get(entity.Id);
    }

    public async Task Delete(Guid clinicianId)
    {
        var caller = await GetCallerStaff(StaffRoleConstants.Admin);

        var entity = await _context.Clinician
            .NotDeleted()
            .FirstOrDefaultAsync(x => x.Id == clinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        entity.DeletedAt = _dateService.CurrentDate;
        entity.DeletedByUserId = caller.Id;
        entity.IsActive = false;

        await _context.SaveChangesAsync();
    }

    private static string? FirstNonBlank(params string?[] values)
        => values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
