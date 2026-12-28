using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Clinicians")]
public class ClinicianController : AppControllerBase
{
    internal const string ControllerMainPath = "clinician";
    internal const string MePath = "me";
    internal const string ClinicianPath = "{clinicianId:guid}";

    public ClinicianController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists clinicians with search, filters and paging")]
    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView)]
    public async Task<ActionResult<PaginatedResponseModel<ClinicianModel>>> Get([FromQuery, Required] ClinicianListQueryModel model)
        => Ok(await _mediator.Send(new GetClinicianQuery(model)));

    // Self-service: a clinician reads their own record, so the service (staff or the clinician themselves) is the gate.
    [SwaggerOperation(Summary = "Gets the signed-in clinician's own record")]
    [HttpGet(MePath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ClinicianModel>> GetMe()
        => Ok(await _mediator.Send(new MeClinicianQuery()));

    [SwaggerOperation(Summary = "Gets one clinician (staff, or the clinician themselves)")]
    [HttpGet(ClinicianPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ClinicianModel>> GetClinician([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new FindClinicianQuery(clinicianId)));

    [SwaggerOperation(Summary = "Adds a clinician; with an NPI, the name is filled from NpiData and the first exclusion check runs")]
    [HttpPost]
    [HasPermission(PermissionConstants.ClinicianEdit)]
    public async Task<ActionResult<ClinicianModel>> Create([FromBody, Required] CreateClinicianModel model)
        => Ok(await _mediator.Send(new CreateClinicianCommand(model)));

    [SwaggerOperation(Summary = "Updates a clinician")]
    [HttpPut]
    [HasPermission(PermissionConstants.ClinicianEdit)]
    public async Task<ActionResult<ClinicianModel>> Update([FromBody, Required] UpdateClinicianModel model)
        => Ok(await _mediator.Send(new UpdateClinicianCommand(model)));

    [SwaggerOperation(Summary = "Removes a clinician (soft delete, admin only)")]
    [HttpDelete(ClinicianPath)]
    [HasPermission(PermissionConstants.ClinicianDelete)]
    public async Task<ActionResult> Delete([FromRoute, Required] Guid clinicianId)
    {
        await _mediator.Send(new DeleteClinicianCommand(clinicianId));
        return NoContent();
    }
}
