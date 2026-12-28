using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Queries;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Assignments")]
public class AssignmentController : AppControllerBase
{
    internal const string ControllerMainPath = "assignment";
    internal const string AssignmentPath = "{assignmentId:guid}";
    internal const string RequestMissingPath = AssignmentPath + "/request-missing";
    internal const string PacketPath = AssignmentPath + "/packet";

    public AssignmentController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    // A clinician lists their own (ClinicianId = themselves), so the service is the gate here.
    [SwaggerOperation(Summary = "Lists assignments with filters and paging (staff, or a clinician's own)")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<PaginatedResponseModel<AssignmentModel>>> Get([FromQuery, Required] AssignmentQueryModel model)
        => Ok(await _mediator.Send(new GetAssignmentQuery(model)));

    [SwaggerOperation(Summary = "Gets one assignment with its requirement checklist (staff, or the clinician it belongs to)")]
    [HttpGet(AssignmentPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<AssignmentModel>> GetAssignment([FromRoute, Required] Guid assignmentId)
        => Ok(await _mediator.Send(new FindAssignmentQuery(assignmentId)));

    [SwaggerOperation(Summary = "Adds an assignment; its readiness is worked out at once")]
    [HttpPost]
    [HasPermission(PermissionConstants.AssignmentEdit)]
    public async Task<ActionResult<AssignmentModel>> Create([FromBody, Required] CreateAssignmentModel model)
        => Ok(await _mediator.Send(new CreateAssignmentCommand(model)));

    [SwaggerOperation(Summary = "Updates an assignment, including its status (set Cancelled to cancel)")]
    [HttpPut]
    [HasPermission(PermissionConstants.AssignmentEdit)]
    public async Task<ActionResult<AssignmentModel>> Update([FromBody, Required] UpdateAssignmentModel model)
        => Ok(await _mediator.Send(new UpdateAssignmentCommand(model)));

    [SwaggerOperation(Summary = "Emails and texts the clinician what the assignment still needs")]
    [HttpPost(RequestMissingPath)]
    [HasPermission(PermissionConstants.AssignmentEdit)]
    public async Task<ActionResult<MessageSendResultModel>> CreateMissingRequest([FromRoute, Required] Guid assignmentId)
        => Ok(await _mediator.Send(new RequestMissingAssignmentCommand(assignmentId)));

    [SwaggerOperation(Summary = "Builds a packet from the credentials that meet the assignment's requirements")]
    [HttpPost(PacketPath)]
    [HasPermission(PermissionConstants.PacketCreate)]
    public async Task<ActionResult<CreatedPacketModel>> CreatePacket([FromRoute, Required] Guid assignmentId, [FromBody, Required] BuildAssignmentPacketModel model)
    {
        model.AssignmentId = assignmentId;
        return Ok(await _mediator.Send(new BuildPacketAssignmentCommand(model)));
    }
}
