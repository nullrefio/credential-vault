using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Health and screening item types")]
public class HealthItemTypeController : AppControllerBase
{
    internal const string ControllerMainPath = "health-item-type";

    public HealthItemTypeController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Every health and screening item type with its validity rule")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<HealthItemTypeModel>>> Get()
        => Ok(await _mediator.Send(new GetHealthItemTypeQuery()));

    [SwaggerOperation(Summary = "Add or change a health item type (Admin)")]
    [HttpPut]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<HealthItemTypeModel>> Update([FromBody, Required] SaveHealthItemTypeModel model)
        => Ok(await _mediator.Send(new UpdateHealthItemTypeCommand(model)));
}
