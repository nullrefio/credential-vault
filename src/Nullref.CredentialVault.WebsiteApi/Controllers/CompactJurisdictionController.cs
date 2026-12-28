using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Licensure compacts")]
public class CompactJurisdictionController : AppControllerBase
{
    internal const string ControllerMainPath = "compact-jurisdiction";

    public CompactJurisdictionController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "The Nurse Licensure Compact member list, with whether each state has implemented it")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<CompactJurisdictionModel>>> Get()
        => Ok(await _mediator.Send(new GetCompactJurisdictionQuery()));
}
