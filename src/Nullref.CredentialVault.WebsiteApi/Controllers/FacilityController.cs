using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Facility.Queries;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Facilities")]
public class FacilityController : AppControllerBase
{
    internal const string ControllerMainPath = "facility";
    internal const string FacilityPath = "{facilityId:guid}";

    public FacilityController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists facilities with search and paging")]
    [HttpGet]
    [HasPermission(PermissionConstants.FacilityView)]
    public async Task<ActionResult<PaginatedResponseModel<FacilityModel>>> Get([FromQuery, Required] FacilityQueryModel model)
        => Ok(await _mediator.Send(new GetFacilityQuery(model)));

    [SwaggerOperation(Summary = "Gets one facility")]
    [HttpGet(FacilityPath)]
    [HasPermission(PermissionConstants.FacilityView)]
    public async Task<ActionResult<FacilityModel>> GetFacility([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new FindFacilityQuery(facilityId)));

    [SwaggerOperation(Summary = "Adds a facility")]
    [HttpPost]
    [HasPermission(PermissionConstants.FacilityEdit)]
    public async Task<ActionResult<FacilityModel>> Create([FromBody, Required] CreateFacilityModel model)
        => Ok(await _mediator.Send(new CreateFacilityCommand(model)));

    [SwaggerOperation(Summary = "Updates a facility, or makes it inactive")]
    [HttpPut]
    [HasPermission(PermissionConstants.FacilityEdit)]
    public async Task<ActionResult<FacilityModel>> Update([FromBody, Required] UpdateFacilityModel model)
        => Ok(await _mediator.Send(new UpdateFacilityCommand(model)));
}

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Requirement sets")]
public class RequirementSetController : AppControllerBase
{
    internal const string ControllerMainPath = "requirement-set";
    internal const string SetPath = "{requirementSetId:guid}";

    public RequirementSetController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists requirement sets, including the agency library, with their lines")]
    [HttpGet]
    [HasPermission(PermissionConstants.FacilityView)]
    public async Task<ActionResult<PaginatedResponseModel<RequirementSetModel>>> Get([FromQuery, Required] RequirementSetQueryModel model)
        => Ok(await _mediator.Send(new GetRequirementSetQuery(model)));

    [SwaggerOperation(Summary = "Gets one requirement set")]
    [HttpGet(SetPath)]
    [HasPermission(PermissionConstants.FacilityView)]
    public async Task<ActionResult<RequirementSetModel>> GetRequirementSet([FromRoute, Required] Guid requirementSetId)
        => Ok(await _mediator.Send(new FindRequirementSetQuery(requirementSetId)));

    [SwaggerOperation(Summary = "Adds a requirement set, optionally copied from another")]
    [HttpPost]
    [HasPermission(PermissionConstants.FacilityEdit)]
    public async Task<ActionResult<RequirementSetModel>> Create([FromBody, Required] CreateRequirementSetModel model)
        => Ok(await _mediator.Send(new CreateRequirementSetCommand(model)));

    [SwaggerOperation(Summary = "Updates a requirement set and its lines")]
    [HttpPut]
    [HasPermission(PermissionConstants.FacilityEdit)]
    public async Task<ActionResult<RequirementSetModel>> Update([FromBody, Required] UpdateRequirementSetModel model)
        => Ok(await _mediator.Send(new UpdateRequirementSetCommand(model)));
}
