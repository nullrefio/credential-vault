using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Alerts")]
public class AlertController : AppControllerBase
{
    internal const string ControllerMainPath = "alert";
    internal const string AcknowledgePath = "{alertId:guid}/acknowledge";

    public AlertController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists alerts, open ones by default, newest first")]
    [HttpGet]
    [HasPermission(PermissionConstants.AlertView)]
    public async Task<ActionResult<PaginatedResponseModel<AlertModel>>> Get([FromQuery, Required] AlertQueryModel model)
        => Ok(await _mediator.Send(new GetAlertQuery(model)));

    [SwaggerOperation(Summary = "Marks an alert seen")]
    [HttpPut(AcknowledgePath)]
    [HasPermission(PermissionConstants.AlertAcknowledge)]
    public async Task<ActionResult<AlertModel>> UpdateAcknowledge([FromRoute, Required] Guid alertId)
        => Ok(await _mediator.Send(new AcknowledgeAlertCommand(alertId)));
}
