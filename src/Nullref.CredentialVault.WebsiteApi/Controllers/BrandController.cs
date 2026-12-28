using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Brands")]
public class BrandController : AppControllerBase
{
    internal const string ControllerMainPath = "brand";

    public BrandController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    // The service is the gate (any active staff seat); ClinicianView would also work but the filter and the add-clinician
    // form need the list for every seat that can open the clinician page.
    [SwaggerOperation(Summary = "Lists the staffing brands")]
    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView)]
    public async Task<ActionResult<ListItemsModel<BrandModel>>> Get()
        => Ok(await _mediator.Send(new GetBrandQuery()));
}
