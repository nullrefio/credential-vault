using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Background check and drug screen orders")]
public class ScreeningOrderController : AppControllerBase
{
    internal const string ControllerMainPath = "screening-order";
    internal const string CancelPath = "{screeningOrderId:guid}/cancel";

    public ScreeningOrderController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "A clinician's screening orders; the outcome is shown only to seats that may see health results")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<ScreeningOrderModel>>> Get([FromQuery, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetScreeningOrderQuery(clinicianId)));

    [SwaggerOperation(Summary = "Orders a background check or drug screen through the screening vendor")]
    [HttpPost]
    [HasPermission(PermissionConstants.ScreeningOrder)]
    public async Task<ActionResult<ScreeningOrderModel>> Create([FromBody, Required] CreateScreeningOrderModel model)
        => Ok(await _mediator.Send(new CreateScreeningOrderCommand(model)));

    [SwaggerOperation(Summary = "Cancels an order that has not completed")]
    [HttpPut(CancelPath)]
    [HasPermission(PermissionConstants.ScreeningOrder)]
    public async Task<ActionResult<ScreeningOrderModel>> UpdateCancel([FromRoute, Required] Guid screeningOrderId)
        => Ok(await _mediator.Send(new CancelScreeningOrderCommand(screeningOrderId)));
}
