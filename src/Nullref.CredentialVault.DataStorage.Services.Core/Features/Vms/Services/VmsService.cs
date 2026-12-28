using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Utilities;
using Nullref.CredentialVault.Integrations.Vms.Models;
using Nullref.CredentialVault.Integrations.Vms.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Services;

public interface IVmsService
{
    [QueryMethod("ForAssignment")]
    Task<ListItemsModel<VmsSubmissionModel>> GetForAssignment(Guid assignmentId);

    /// <summary>Builds the packet for a Ready assignment and sends it to the facility's vendor management system.</summary>
    [CommandMethod("Submit")]
    Task<VmsSubmissionModel> CreateSubmission(SubmitVmsModel model);

    /// <summary>Asks the system where each open submission stands and records what changed. Acts as the system. Returns the number that changed.</summary>
    Task<int> Advance();
}

/// <summary>
/// Submitting cleared clinicians to a facility's vendor management system. A submission needs a <b>Ready</b> assignment at a facility with a
/// system set up; the packet is built here and only its id goes to the connector (no link or token is stored or sent). A submission the system
/// answered NeedsInfo, Rejected or never took can be sent again; one that is Submitted or Accepted cannot.
/// </summary>
[ScopedLifetime]
public class VmsService : ServiceBase, IVmsService
{
    private static readonly StaffRoleConstants[] Writers = [StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter];
    private static readonly VmsStatusConstants[] Live = [VmsStatusConstants.Submitted, VmsStatusConstants.Accepted];

    private readonly IVmsConnector _connector;
    private readonly IAssignmentService _assignments;

    public VmsService(IServiceConfiguration serviceConfiguration, IVmsConnector connector, IAssignmentService assignments) : base(serviceConfiguration)
    {
        _connector = connector.ThrowIfArgumentNull();
        _assignments = assignments.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<VmsSubmissionModel>> GetForAssignment(Guid assignmentId)
    {
        await GetCallerStaff();
        return await _context.VmsSubmission
            .AsNoTracking()
            .Where(x => x.AssignmentId == assignmentId)
            .OrderByDescending(x => x.SubmittedTimestamp)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }

    public async Task<VmsSubmissionModel> CreateSubmission(SubmitVmsModel model)
    {
        var caller = await GetCallerStaff(Writers);
        var assignment = await _context.Assignment.Include(x => x.Clinician).Include(x => x.Facility).FirstOrDefaultAsync(x => x.Id == model.AssignmentId)
            ?? throw new EntityNotFoundException(nameof(_context.Assignment));

        if (!AssignmentReadinessService.Open.Contains(assignment.Status))
            throw ValidationFailure.For(nameof(model.AssignmentId), "This assignment is completed or cancelled.");
        if (assignment.Facility.VmsKind is VmsKindConstants.None or VmsKindConstants.Unknown)
            throw ValidationFailure.For(nameof(model.AssignmentId), "This facility has no vendor management system set up.");
        if (string.IsNullOrWhiteSpace(assignment.Facility.VmsFacilityCode))
            throw ValidationFailure.For(nameof(model.AssignmentId), "Add the facility's code in its vendor management system first.");
        if (assignment.ReadinessStatus != ReadinessStatusConstants.Ready)
            throw ValidationFailure.For(nameof(model.AssignmentId), "Only an assignment that is Ready can be submitted: everything the facility asks for must be on file and verified.");
        if (await _context.VmsSubmission.AnyAsync(x => x.AssignmentId == assignment.Id && Live.Contains(x.Status)))
            throw new EntityExistsException(nameof(_context.VmsSubmission));
        if (!_connector.Available(assignment.Facility.VmsKind, assignment.Clinician.IsDemo))
            throw ValidationFailure.For(nameof(model.AssignmentId), "This facility's vendor management system is not connected.");

        var packet = (await _assignments.BuildPacket(new BuildAssignmentPacketModel { AssignmentId = assignment.Id, ExpiresInDays = 30, IncludeEvidence = true })).Packet;
        var now = _dateService.CurrentDate;
        var name = $"{assignment.Clinician.FirstName} {assignment.Clinician.LastName}";
        var result = await _connector.Submit(new VmsSubmitRequest(
            assignment.Id, name, assignment.Facility.Name, assignment.Facility.VmsFacilityCode, assignment.Facility.VmsKind, packet.PacketId, packet.Title, assignment.Clinician.IsDemo));

        var row = new DbEntity.VmsSubmission
        {
            AssignmentId = assignment.Id,
            ClinicianId = assignment.ClinicianId,
            PacketId = packet.PacketId,
            Kind = assignment.Facility.VmsKind,
            FacilityCode = assignment.Facility.VmsFacilityCode,
            Reference = result.Reference,
            Status = result.Taken ? VmsStatusConstants.Submitted : VmsStatusConstants.NotSent,
            Note = Trim(result.Message),
            SubmittedByUserId = caller.Id,
            SubmittedTimestamp = now,
            History = [new DbEntity.VmsHistoryEntry { Status = result.Taken ? VmsStatusConstants.Submitted : VmsStatusConstants.NotSent, At = now, Note = Trim(result.Message) }],
        };
        _context.VmsSubmission.Add(row);
        _context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
        {
            Service = IntegrationService.VmsService, Kind = "VmsSubmit", ClinicianId = assignment.ClinicianId, Detail = row.Status.ToString(),
            Outcome = result.Taken ? IntegrationOutcomeConstants.Succeeded : IntegrationOutcomeConstants.Failed, Message = Trim(result.Message ?? assignment.Facility.Name), OccurredTimestamp = now,
        });
        await _context.SaveChangesAsync();
        return row.ToModel();
    }

    public async Task<int> Advance()
    {
        var now = _dateService.CurrentDate;
        var open = await _context.VmsSubmission.Include(x => x.Assignment).ThenInclude(x => x.Clinician)
            .Where(x => x.Status == VmsStatusConstants.Submitted && x.Reference != null).ToListAsync();

        var changed = 0;
        foreach (var row in open)
        {
            try
            {
                var status = await _connector.GetStatus(new VmsStatusRequest(row.Reference!, row.SubmittedTimestamp, now, row.FacilityCode, row.Assignment.Clinician.IsDemo));
                row.LastCheckedTimestamp = now;
                if (status is null || status.Status == row.Status) continue;

                row.Status = status.Status;
                row.Note = Trim(status.Note);
                // A new list, not an Add: EF does not see an in-place change to a JSON column.
                row.History = [.. row.History ?? [], new DbEntity.VmsHistoryEntry { Status = status.Status, At = now, Note = Trim(status.Note) }];
                _context.IntegrationEvent.Add(new DbEntity.IntegrationEvent
                {
                    Service = IntegrationService.VmsService, Kind = "VmsStatus", ClinicianId = row.ClinicianId, Detail = status.Status.ToString(), Outcome = IntegrationOutcomeConstants.Succeeded,
                    Message = Trim(status.Note), OccurredTimestamp = now,
                });
                changed++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reading the vendor management system status for submission {Id} failed.", row.Id);
            }
        }

        await _context.SaveChangesAsync();
        return changed;
    }

    private static string? Trim(string? text)
        => text is null ? null : text.Length <= DbEntity.VmsSubmission.MaxLengthValues.Note ? text : text[..DbEntity.VmsSubmission.MaxLengthValues.Note];
}
