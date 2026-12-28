using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Vms.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Submitting a cleared clinician to a facility's vendor management system")]
public class VmsController : AppControllerBase
{
    internal const string ControllerMainPath = "vms";
    internal const string SubmissionPath = "assignment/{assignmentId:guid}/submission";

    public VmsController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "What has been sent to the facility's system for an assignment, newest first, with every status it reported")]
    [HttpGet(SubmissionPath)]
    [HasPermission(PermissionConstants.AssignmentView)]
    public async Task<ActionResult<ListItemsModel<VmsSubmissionModel>>> GetSubmissions([FromRoute, Required] Guid assignmentId)
        => Ok(await _mediator.Send(new ForAssignmentVmsQuery(assignmentId)));

    [SwaggerOperation(Summary = "Builds the packet for a Ready assignment and submits it to the facility's system")]
    [HttpPost(SubmissionPath)]
    [HasPermission(PermissionConstants.AssignmentEdit)]
    public async Task<ActionResult<VmsSubmissionModel>> CreateSubmission([FromRoute, Required] Guid assignmentId)
        => Ok(await _mediator.Send(new SubmitVmsCommand(new SubmitVmsModel { AssignmentId = assignmentId })));
}
