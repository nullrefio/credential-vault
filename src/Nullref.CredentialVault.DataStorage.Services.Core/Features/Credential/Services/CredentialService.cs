using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;
using Nullref.CredentialVault.Integrations.Licensing.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;

public interface ICredentialService
{
    [QueryMethod]
    Task<PaginatedResponseModel<CredentialModel>> Get(CredentialListQueryModel query);

    [QueryMethod("Find")]
    Task<CredentialModel> Get(Guid credentialId);

    [CommandMethod]
    Task<CredentialModel> Create(CreateCredentialModel model);

    [CommandMethod]
    Task<CredentialModel> Update(UpdateCredentialModel model);

    [CommandMethod]
    Task Delete(Guid credentialId);
}

/// <summary>
/// Credentials. Staff (Admin, Credentialer, Recruiter) write for anyone; a clinician sees and edits only their own.
/// <b>Status is never set here</b>: a new row is Unverified, and any change that makes an old check stale goes through
/// <see cref="ICredentialStatusService.Recompute"/>, the only place status changes.
/// </summary>
[ScopedLifetime]
public class CredentialService : ServiceBase, ICredentialService
{
    private readonly ICredentialStatusService _status;
    private readonly IAssignmentReadinessService _readiness;
    private readonly IHealthRecordAccess _health;

    public CredentialService(IServiceConfiguration serviceConfiguration, ICredentialStatusService status, IAssignmentReadinessService readiness, IHealthRecordAccess health)
        : base(serviceConfiguration)
    {
        _health = health.ThrowIfArgumentNull();
        _status = status.ThrowIfArgumentNull();
        _readiness = readiness.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<CredentialModel>> Get(CredentialListQueryModel query)
    {
        query.Validate();

        // A clinician may list only their own; staff may list anyone's, or everyone's.
        if (query.ClinicianFilter is { } clinicianId) await EnsureStaffOrSelf(clinicianId);
        else await GetCallerStaff();

        var now = _dateService.CurrentDate;
        var horizon = query.ExpiringWithinDays is { } days ? now.Date.AddDays(days) : (DateTime?)null;

        var lambda = _context.Credential
            .AsNoTracking()
            .NotDeleted()
            .WithCredentialIncludes()
            .WhereNotNull(query.ClinicianFilter, value => x => x.ClinicianId == value)
            .WhereAnyMatch(query.TypeFilter, x => x.Type)
            .WhereAnyMatch(query.StatusFilter, x => x.Status)
            .WhereNotNull(horizon, value => x => x.ExpiryDate != null && x.ExpiryDate <= value)
            .WhereContainsCi(query.Search?.Trim(), x => x.Number, x => x.IssuingBody, x => x.Clinician.LastName, x => x.Clinician.FirstName);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        var page = await lambda
            .Mapper(query, x => x.ToModel(now))
            .ApplySort()
            .ToPagedModel(cacher);
        await FillCheckSources(page.Items);
        await ApplyHealthVisibility(page.Items);
        return page;
    }

    /// <summary>
    /// Health items are for the clinician, Credentialers and Admins. For anyone else the row says only that the item is on file: result, date,
    /// number and issuer are removed. Each staff view of a health item the caller may see is written to the access log.
    /// </summary>
    private async Task ApplyHealthVisibility(IEnumerable<CredentialModel> models)
    {
        var seen = new Dictionary<Guid, bool>();
        foreach (var model in models.Where(x => HealthRules.IsHealthType(x.Type)))
        {
            if (!seen.TryGetValue(model.ClinicianId, out var allowed))
                seen[model.ClinicianId] = allowed = await _health.CanSeeResults(model.ClinicianId);

            if (allowed)
            {
                await _health.Log(model.ClinicianId, model.CredentialId, HealthRecordAccess.ViewItem);
                continue;
            }

            model.IsRestricted = true;
            model.Result = null;
            model.ResultDate = null;
            model.Number = null;
            model.IssuingBody = null;
        }
    }

    /// <summary>The source of each credential's latest verification, in one query for the page.</summary>
    private async Task FillCheckSources(IEnumerable<CredentialModel> models)
    {
        var list = models.ToList();
        if (list.Count == 0) return;
        var ids = list.Select(x => x.CredentialId).ToList();
        var latest = (await _context.Verification.AsNoTracking()
                .Where(x => ids.Contains(x.CredentialId))
                .OrderByDescending(x => x.CheckedTimestamp)
                .Select(x => new { x.CredentialId, x.Source })
                .ToListAsync())
            .GroupBy(x => x.CredentialId)
            .ToDictionary(x => x.Key, x => x.First().Source);
        foreach (var model in list)
            model.LatestCheckSource = latest.TryGetValue(model.CredentialId, out var source) ? source : null;
    }

    public async Task<CredentialModel> Get(Guid credentialId)
    {
        var entity = await Load(credentialId, tracked: false);
        await EnsureStaffOrSelf(entity.ClinicianId);
        var model = entity.ToModel(_dateService.CurrentDate);
        await FillCheckSources([model]);
        await ApplyHealthVisibility([model]);
        return model;
    }

    public async Task<CredentialModel> Create(CreateCredentialModel model)
    {
        model.Validate();
        await EnsureStaffOrSelf(model.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        await _context.Clinician
            .AnyAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var number = model.Number;
        var state = model.IssuingState?.ToUpperInvariant();
        await EnsureMultistateAllowed(model.IsMultistate, model.ClinicianId, model.Type, model.SubType, state);
        await EnsureResultAllowed(model.Type, model.SubType, model.Result, model.ResultDate);
        var expiry = model.ExpiryDate.ToDateTime() ?? await DefaultExpiry(model.Type, model.SubType, model.ResultDate);

        if (number is not null && await _context.Credential.AnyAsync(x =>
                x.ClinicianId == model.ClinicianId && x.Type == model.Type && x.Number == number
                && x.IssuingState == state && x.DeletedAt == null))
            throw new EntityExistsException("That credential is already on file.");

        var entity = new DbEntity.Credential
        {
            ClinicianId = model.ClinicianId,
            Type = model.Type,
            SubType = model.SubType,
            IssuingBody = model.IssuingBody,
            IssuingState = state,
            IsMultistate = model.IsMultistate,
            CompactJurisdiction = model.IsMultistate ? state : null,
            Number = number,
            IssueDate = model.IssueDate.ToDateTime(),
            Result = model.Result ?? HealthResultConstants.Unknown,
            ResultDate = model.ResultDate.ToDateTime(),
            ExpiryDate = expiry,
            Status = CredentialStatusConstants.Unverified,
            StatusTimestamp = _dateService.CurrentDate,
        };
        _context.Credential.Add(entity);
        _context.CredentialRevision.Add(await Revision(entity, RevisionKindConstants.Created));
        await _context.SaveChangesAsync();

        // An already-expired date should read Expired straight away.
        await _status.Recompute(entity.Id);

        return await Get(entity.Id);
    }

    public async Task<CredentialModel> Update(UpdateCredentialModel model)
    {
        model.Validate();

        var entity = await Load(model.CredentialId, tracked: true);
        await EnsureStaffOrSelf(entity.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        var number = model.Number;
        var state = model.IssuingState?.ToUpperInvariant();
        var body = model.IssuingBody;
        var subType = model.SubType;
        await EnsureMultistateAllowed(model.IsMultistate, entity.ClinicianId, entity.Type, subType, state);
        await EnsureResultAllowed(entity.Type, subType, model.Result, model.ResultDate);
        var multistateChanged = entity.IsMultistate != model.IsMultistate || (model.IsMultistate && entity.CompactJurisdiction != state);
        var issue = model.IssueDate.ToDateTime();
        var resultDate = model.ResultDate.ToDateTime();
        var expiry = model.ExpiryDate.ToDateTime() ?? await DefaultExpiry(entity.Type, subType, model.ResultDate);

        // Dates count too: otherwise a holder could stretch the expiry of a checked credential without anyone re-checking it.
        var identityChanged = entity.Number != number || entity.SubType != subType || entity.IssuingState != state || entity.IssuingBody != body
            || entity.IssueDate != issue || entity.ExpiryDate != expiry || entity.Result != (model.Result ?? HealthResultConstants.Unknown) || entity.ResultDate != resultDate;

        entity.Number = number;
        entity.SubType = subType;
        entity.IssuingState = state;
        entity.IsMultistate = model.IsMultistate;
        entity.CompactJurisdiction = model.IsMultistate ? state : null;
        entity.IssuingBody = body;
        entity.IssueDate = issue;
        entity.ExpiryDate = expiry;
        entity.Result = model.Result ?? HealthResultConstants.Unknown;
        entity.ResultDate = resultDate;

        if (identityChanged)
        {
            // The details are what was checked; once they change every earlier check is about a different thing.
            // Writing a Pending verification makes "latest verification" say so, and Recompute then returns Unverified.
            _context.Verification.Add(new DbEntity.Verification
            {
                CredentialId = entity.Id,
                Source = VerificationSourceConstants.Manual,
                Status = VerificationStatusConstants.Pending,
                CheckedTimestamp = _dateService.CurrentDate,
                CheckedByUserId = _userContextService.UserId,
                Notes = "Credential details changed; earlier checks no longer apply.",
            });
        }

        if (identityChanged)
            _context.CredentialRevision.Add(await Revision(entity, RevisionKindConstants.Updated));

        await _context.SaveChangesAsync();
        await _status.Recompute(entity.Id);

        // A compact license meets other states' requirements, so flipping the flag can change readiness on its own.
        if (multistateChanged)
            await _readiness.RecomputeForClinician(entity.ClinicianId);

        return await Get(entity.Id);
    }

    /// <summary>A result belongs only on a health item, and a declination only on an item type that allows one.</summary>
    private async Task EnsureResultAllowed(CredentialTypeConstants type, string? subType, HealthResultConstants? result, NodaTime.LocalDate? resultDate)
    {
        if (result is null or HealthResultConstants.Unknown)
        {
            if (resultDate is not null && !HealthRules.IsHealthType(type))
                throw ValidationFailure.For(nameof(CreateCredentialModel.ResultDate), "Only a health or screening item has a result date.");
            return;
        }

        if (!HealthRules.IsHealthType(type))
            throw ValidationFailure.For(nameof(CreateCredentialModel.Result), "Only a health or screening item has a result.");

        if (result == HealthResultConstants.DeclinedWithExemption)
        {
            var rule = await HealthItemTypeService.Find(_context, type, subType);
            if (rule is not { AllowsDeclination: true })
                throw ValidationFailure.For(nameof(CreateCredentialModel.Result), "This item cannot be declined.");
        }
    }

    /// <summary>The expiry the item type's rule gives for the day it was done, so staff do not type it. Null when there is no rule or no result date.</summary>
    private async Task<DateTime?> DefaultExpiry(CredentialTypeConstants type, string? subType, NodaTime.LocalDate? resultDate)
    {
        if (resultDate is null) return null;
        var rule = await HealthItemTypeService.Find(_context, type, subType);
        return rule is null ? null : HealthRules.ExpiryFor(new HealthValidity(rule.ValidityKind, rule.ValidityAmount, rule.SeasonEndMonth, rule.SeasonEndDay), resultDate.Value.ToDateTime());
    }

    /// <summary>Only an RN or LPN/LVN license from an implemented compact state can be multistate; anything else is a mistake worth saying so.</summary>
    private async Task EnsureMultistateAllowed(bool isMultistate, Guid clinicianId, CredentialTypeConstants type, string? subType, string? state)
    {
        if (!isMultistate) return;

        var implemented = await CompactRules.ImplementedStates(_context.CompactJurisdiction);
        var profession = await _context.Clinician.AsNoTracking().Where(x => x.Id == clinicianId).Select(x => x.Profession).FirstOrDefaultAsync();
        var kind = NursysRules.Kind(profession, subType);
        if (!CompactRules.MayBeMultistate(type, state, kind, implemented))
            throw ValidationFailure.For(nameof(CreateCredentialModel.IsMultistate), "A multistate license must be an RN or LPN license from a state that has put the Nurse Licensure Compact into effect.");
    }

    public async Task Delete(Guid credentialId)
    {
        var entity = await Load(credentialId, tracked: true);
        await EnsureStaffOrSelf(entity.ClinicianId, StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        // Soft delete: verifications, alerts and packets that cite it are historical facts.
        entity.DeletedAt = _dateService.CurrentDate;
        _context.CredentialRevision.Add(await Revision(entity, RevisionKindConstants.Deleted));
        await _context.SaveChangesAsync();

        // A requirement it met is now missing.
        await _readiness.RecomputeForClinician(entity.ClinicianId);
    }

    /// <summary>What the credential says after this change, with who made it. Saved in the same call as the change.</summary>
    private async Task<DbEntity.CredentialRevision> Revision(DbEntity.Credential entity, RevisionKindConstants kind)
    {
        var userId = _userContextService.UserId;
        var name = await _context.StaffUser.AsNoTracking().Where(x => x.Id == userId).Select(x => x.DisplayName).FirstOrDefaultAsync()
            ?? await _context.Clinician.AsNoTracking().Where(x => x.Id == userId).Select(x => x.FirstName + " " + x.LastName).FirstOrDefaultAsync();
        return new DbEntity.CredentialRevision
        {
            CredentialId = entity.Id,
            ClinicianId = entity.ClinicianId,
            Kind = kind,
            RevisedTimestamp = _dateService.CurrentDate,
            Type = entity.Type,
            SubType = entity.SubType,
            IssuingBody = entity.IssuingBody,
            IssuingState = entity.IssuingState,
            Number = entity.Number,
            IssueDate = entity.IssueDate,
            ExpiryDate = entity.ExpiryDate,
            ChangedByUserId = userId == Guid.Empty ? null : userId,
            ChangedByName = name,
        };
    }

    private async Task<DbEntity.Credential> Load(Guid credentialId, bool tracked)
    {
        var query = tracked ? _context.Credential.AsQueryable() : _context.Credential.AsNoTracking();
        return await query
            .NotDeleted()
            .WithCredentialIncludes()
            .FirstOrDefaultAsync(x => x.Id == credentialId)
            .ThrowIfNotFoundAsync(nameof(_context.Credential));
    }
}
