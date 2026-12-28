using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;

public interface IAssignmentService
{
    [QueryMethod]
    Task<PaginatedResponseModel<AssignmentModel>> Get(AssignmentQueryModel query);

    [QueryMethod("Find")]
    Task<AssignmentModel> Get(Guid assignmentId);

    [CommandMethod]
    Task<AssignmentModel> Create(CreateAssignmentModel model);

    [CommandMethod]
    Task<AssignmentModel> Update(UpdateAssignmentModel model);

    /// <summary>Emails and texts the clinician exactly what the assignment still needs, with a link to upload it.</summary>
    [CommandMethod("RequestMissing")]
    Task<MessageSendResultModel> RequestMissing(Guid assignmentId);

    /// <summary>Builds a packet from the credentials that meet the requirement set, ready to send or submit.</summary>
    [CommandMethod("BuildPacket")]
    Task<CreatedPacketModel> BuildPacket(BuildAssignmentPacketModel model);
}

/// <summary>
/// Assignments. Every active staff seat reads; Admin, Credentialer and Recruiter write; a clinician reads only their own.
/// <b>Readiness is never set here</b>: it is worked out by <see cref="IAssignmentReadinessService"/> after every change. Bill
/// rates are shown to, and accepted from, an Admin only until the Insights role exists.
/// </summary>
[ScopedLifetime]
public class AssignmentService : ServiceBase, IAssignmentService
{
    private static readonly StaffRoleConstants[] Writers = [StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter];

    private readonly IAssignmentReadinessService _readiness;
    private readonly INotificationService _notifications;
    private readonly IPacketService _packets;

    public AssignmentService(IServiceConfiguration serviceConfiguration, IAssignmentReadinessService readiness, INotificationService notifications, IPacketService packets)
        : base(serviceConfiguration)
    {
        _readiness = readiness.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _packets = packets.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<AssignmentModel>> Get(AssignmentQueryModel query)
    {
        query.Validate();

        // A clinician may list only their own; staff may list anyone's, or everyone's.
        if (query.ClinicianId is { } clinicianId) await EnsureStaffOrSelf(clinicianId);
        else await GetCallerStaff();

        var showRates = await CanSeeRates();
        var today = _dateService.CurrentDate.Date;
        var horizon = query.StartsWithinDays is { } days ? today.AddDays(days) : (DateTime?)null;

        var lambda = _context.Assignment
            .AsNoTracking()
            .WithAssignmentIncludes()
            .WhereNotNull(query.ClinicianId, value => x => x.ClinicianId == value)
            .WhereNotNull(query.FacilityId, value => x => x.FacilityId == value)
            .WhereAnyMatch(query.StatusFilter, x => x.Status)
            .WhereAnyMatch(query.ReadinessFilter, x => x.ReadinessStatus)
            .WhereNotNull(horizon, value => x => x.StartDate >= today && x.StartDate <= value)
            .WhereContainsCi(query.Search?.Trim(), x => x.Clinician.LastName, x => x.Clinician.FirstName, x => x.Facility.Name, x => x.Unit);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        if (string.IsNullOrWhiteSpace(query.Order))
            query.Order = nameof(AssignmentModel.StartDate) + ",asc";

        var page = await lambda
            .Mapper(query, x => x.ToModel(showRates))
            .ApplySort()
            .ToPagedModel(cacher);

        if (query.IncludeChecklist) await FillChecklists(page.Items);
        return page;
    }

    public async Task<AssignmentModel> Get(Guid assignmentId)
    {
        var entity = await Load(assignmentId, tracked: false);
        await EnsureStaffOrSelf(entity.ClinicianId);

        var model = entity.ToModel(await CanSeeRates());
        await FillChecklists([model]);
        return model;
    }

    public async Task<AssignmentModel> Create(CreateAssignmentModel model)
    {
        model.Validate();
        await GetCallerStaff(Writers);
        var showRates = await CanSeeRates();

        await _context.Clinician
            .AnyAsync(x => x.Id == model.ClinicianId && x.DeletedAt == null && x.IsActive)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));
        await _context.Facility
            .AnyAsync(x => x.Id == model.FacilityId && x.IsActive)
            .ThrowIfNotFoundAsync(nameof(_context.Facility));
        await EnsureSetUsable(model.RequirementSetId, model.FacilityId);

        var entity = new DbEntity.Assignment
        {
            ClinicianId = model.ClinicianId,
            FacilityId = model.FacilityId,
            RequirementSetId = model.RequirementSetId,
            Unit = model.Unit,
            StartDate = model.StartDate.ToDateTime(),
            EndDate = model.EndDate.ToDateTime(),
            Status = AssignmentStatusConstants.Pending,
            BillRateHourly = showRates ? model.BillRateHourly : null,
            HoursPerWeek = showRates ? model.HoursPerWeek : null,
            ReadinessStatus = ReadinessStatusConstants.Unknown,
            ReadinessTimestamp = _dateService.CurrentDate,
        };
        _context.Assignment.Add(entity);
        await _context.SaveChangesAsync();

        await _readiness.Recompute(entity.Id);
        _context.ChangeTracker.Clear();

        return await Get(entity.Id);
    }

    public async Task<AssignmentModel> Update(UpdateAssignmentModel model)
    {
        model.Validate();
        await GetCallerStaff(Writers);
        var showRates = await CanSeeRates();

        var entity = await _context.Assignment
            .FirstOrDefaultAsync(x => x.Id == model.AssignmentId)
            .ThrowIfNotFoundAsync(nameof(_context.Assignment));

        if (entity.Status is AssignmentStatusConstants.Completed or AssignmentStatusConstants.Cancelled)
            throw ValidationFailure.For(nameof(model.Status), "A completed or cancelled assignment cannot be changed.");

        if (model.RequirementSetId != entity.RequirementSetId)
            await EnsureSetUsable(model.RequirementSetId, entity.FacilityId);

        entity.RequirementSetId = model.RequirementSetId;
        entity.Unit = model.Unit;
        entity.StartDate = model.StartDate.ToDateTime();
        entity.EndDate = model.EndDate.ToDateTime();
        entity.Status = model.Status;
        if (showRates)
        {
            entity.BillRateHourly = model.BillRateHourly;
            entity.HoursPerWeek = model.HoursPerWeek;
        }

        await _context.SaveChangesAsync();
        await _readiness.Recompute(entity.Id);
        _context.ChangeTracker.Clear();

        return await Get(entity.Id);
    }

    public async Task<MessageSendResultModel> RequestMissing(Guid assignmentId)
    {
        await GetCallerStaff(Writers);

        var entity = await Load(assignmentId, tracked: false);
        EnsureOpen(entity);

        var lines = (await Evaluate([entity])).Single().Where(x => x.Result.Gap is not null && !x.Item.IsOptional).ToList();
        if (lines.Count == 0)
            throw ValidationFailure.For(nameof(assignmentId), "Nothing is missing for this assignment.");

        var items = lines
            .Select(x => AssignmentRules.Describe(x.Result.Gap!.Value, AssignmentRules.NameOf(x.Item.CredentialType, x.Item.SubType), x.Result.LapsesOn))
            .ToList();

        var results = await _notifications.SendMissingItemsRequest(entity.ClinicianId, entity.Id, entity.Facility.Name, entity.StartDate, items);

        return new MessageSendResultModel
        {
            Channels = results.Select(x => new MessageSendChannelModel
            {
                Channel = x.Channel,
                Outcome = x.Outcome,
                MessageId = x.MessageId,
                To = x.To,
                Reason = x.Reason,
            }).ToList(),
        };
    }

    public async Task<CreatedPacketModel> BuildPacket(BuildAssignmentPacketModel model)
    {
        model.Validate();
        await GetCallerStaff(Writers);

        var entity = await Load(model.AssignmentId, tracked: false);
        EnsureOpen(entity);

        var credentialIds = (await Evaluate([entity])).Single()
            .Where(x => x.Result.Gap is null && x.Result.Match is { Status: CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring })
            .Select(x => x.Result.Match!.Id)
            .Distinct()
            .ToList();

        if (credentialIds.Count == 0)
            throw ValidationFailure.For(nameof(model.AssignmentId), "No credential that meets a requirement is verified yet, so there is nothing to put in a packet.");

        var title = $"{entity.Facility.Name} - {entity.Clinician.FirstName} {entity.Clinician.LastName}" + (string.IsNullOrWhiteSpace(entity.Unit) ? string.Empty : $" - {entity.Unit}");
        if (title.Length > DbEntity.Packet.MaxLengthValues.Title) title = title[..DbEntity.Packet.MaxLengthValues.Title];

        return await _packets.Create(new CreatePacketModel
        {
            ClinicianId = entity.ClinicianId,
            Title = title,
            RecipientNote = $"For the {entity.RequirementSet.Name} assignment starting {entity.StartDate:MMM d, yyyy}.",
            CredentialIds = credentialIds,
            ExpiresInDays = model.ExpiresInDays,
            IncludeEvidence = model.IncludeEvidence,
        });
    }

    // ------------------------------------------------------------------------------------------------ helpers

    private sealed record Line(DbEntity.RequirementItem Item, ItemResult Result);

    private async Task<DbEntity.Assignment> Load(Guid assignmentId, bool tracked)
    {
        var query = tracked ? _context.Assignment.AsQueryable() : _context.Assignment.AsNoTracking();
        return await query
            .WithAssignmentIncludes()
            .FirstOrDefaultAsync(x => x.Id == assignmentId)
            .ThrowIfNotFoundAsync(nameof(_context.Assignment));
    }

    private static void EnsureOpen(DbEntity.Assignment entity)
    {
        if (!AssignmentReadinessService.Open.Contains(entity.Status))
            throw ValidationFailure.For(nameof(entity.Status), "This assignment is completed or cancelled.");
    }

    /// <summary>A set may be used by an assignment when it is active and either the facility's own or in the library.</summary>
    private async Task EnsureSetUsable(Guid requirementSetId, Guid facilityId)
    {
        var set = await _context.RequirementSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requirementSetId)
            .ThrowIfNotFoundAsync(nameof(_context.RequirementSet));

        if (!set.IsActive || (set.FacilityId is { } owner && owner != facilityId))
            throw ValidationFailure.For(nameof(requirementSetId), "Choose one of this facility's requirement sets, or one from the library.");
    }

    /// <summary>Only a seat that may see rates sees or writes them. Admin for now; the Executive role joins it with Insights.</summary>
    private async Task<bool> CanSeeRates()
    {
        var seat = await _context.StaffUser.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _userContextService.UserId && x.IsActive);
        return seat is not null && RolePermissions.For(seat.Role).Contains(PermissionConstants.AssignmentRates);
    }

    private async Task FillChecklists(List<AssignmentModel> models)
    {
        if (models.Count == 0) return;

        var ids = models.Select(x => x.AssignmentId).ToList();
        var entities = await _context.Assignment
            .AsNoTracking()
            .WithAssignmentIncludes()
            .Where(x => ids.Contains(x.Id))
            .ToListAsync();

        var evaluated = await Evaluate(entities);
        for (var i = 0; i < entities.Count; i++)
        {
            var model = models.First(x => x.AssignmentId == entities[i].Id);
            model.Checklist = evaluated[i]
                .Select(x => x.Result.ToChecklistModel(x.Item, x.Result.LapsesOn, entities[i].Facility.State))
                .ToList();
        }
    }

    /// <summary>Each assignment's requirement lines against its clinician's credentials today. Same order as <paramref name="entities"/>.</summary>
    private async Task<List<List<Line>>> Evaluate(List<DbEntity.Assignment> entities)
    {
        var clinicianIds = entities.Select(x => x.ClinicianId).Distinct().ToList();
        var setIds = entities.Select(x => x.RequirementSetId).Distinct().ToList();

        var credentials = (await _context.Credential
                .AsNoTracking()
                .Where(x => clinicianIds.Contains(x.ClinicianId) && x.DeletedAt == null)
                .Select(x => new { x.ClinicianId, Facts = new CredentialFacts(x.Id, x.Type, x.SubType, x.IssuingState, x.Status, x.ExpiryDate, x.Number, x.IsMultistate, x.Result == HealthResultConstants.DeclinedWithExemption) })
                .ToListAsync())
            .ToLookup(x => x.ClinicianId, x => x.Facts);

        var items = (await _context.RequirementItem
                .AsNoTracking()
                .Where(x => setIds.Contains(x.RequirementSetId))
                .OrderBy(x => x.SortOrder)
                .ToListAsync())
            .ToLookup(x => x.RequirementSetId);

        var implemented = await CompactRules.ImplementedStates(_context.CompactJurisdiction);
        var all = new List<List<Line>>();
        foreach (var entity in entities)
        {
            var setItems = items[entity.RequirementSetId].ToList();
            var results = AssignmentRules.Evaluate(
                setItems.Select(x => new ItemFacts(x.Id, x.CredentialType, x.SubType, x.MustBeVerified, x.MustBeValidThroughAssignmentEnd, x.AcceptsCompactLicense, x.IsOptional, x.AcceptsDeclination)),
                credentials[entity.ClinicianId].ToList(),
                entity.Facility.State,
                entity.EndDate,
                CompactRules.Matcher(implemented, entity.Facility.State));

            all.Add(results.Select((r, index) => new Line(setItems[index], r)).ToList());
        }

        return all;
    }
}
