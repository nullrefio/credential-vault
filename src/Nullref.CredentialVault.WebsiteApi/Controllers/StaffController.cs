using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Staff seats")]
public class StaffController : AppControllerBase
{
    internal const string ControllerMainPath = "staff";
    internal const string SetupLinkPath = "{staffUserId:guid}/setup-link";

    public StaffController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists staff seats (admin only)")]
    [HttpGet]
    [HasPermission(PermissionConstants.StaffView)]
    public async Task<ActionResult<ListItemsModel<StaffUserModel>>> Get()
        => Ok(await _mediator.Send(new GetStaffQuery()));

    [SwaggerOperation(Summary = "Adds a staff seat; the response carries a one-time setup link token")]
    [HttpPost]
    [HasPermission(PermissionConstants.StaffEdit)]
    public async Task<ActionResult<StaffSetupLinkModel>> Create([FromBody, Required] CreateStaffUserModel model)
        => Ok(await _mediator.Send(new CreateStaffCommand(model)));

    [SwaggerOperation(Summary = "Changes a seat's name, role or active flag (never your own role or active flag)")]
    [HttpPut]
    [HasPermission(PermissionConstants.StaffEdit)]
    public async Task<ActionResult<StaffUserModel>> Update([FromBody, Required] UpdateStaffUserModel model)
        => Ok(await _mediator.Send(new UpdateStaffCommand(model)));

    [SwaggerOperation(Summary = "Issues a fresh setup link for a seat, replacing any outstanding one")]
    [HttpPost(SetupLinkPath)]
    [HasPermission(PermissionConstants.StaffEdit)]
    public async Task<ActionResult<StaffSetupLinkModel>> CreateSetupLink([FromRoute, Required] Guid staffUserId)
        => Ok(await _mediator.Send(new SetupLinkStaffCommand(staffUserId)));
}
