using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Integration.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("How the outside connections are doing")]
public class IntegrationController : AppControllerBase
{
    internal const string ControllerMainPath = "integration";
    internal const string PushPath = "hirehub/push";
    internal const string ClinicianPath = "clinician/{clinicianId:guid}";

    public IntegrationController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "One card per connection: connected, last activity, items and failures in the last seven days, recent errors")]
    [HttpGet]
    [HasPermission(PermissionConstants.IntegrationView)]
    public async Task<ActionResult<IntegrationStatusModel>> GetStatus()
        => Ok(await _mediator.Send(new StatusIntegrationQuery()));

    [SwaggerOperation(Summary = "Whether a clinician is in HireHub and the standing it was last sent")]
    [HttpGet(ClinicianPath)]
    [HasPermission(PermissionConstants.IntegrationView)]
    public async Task<ActionResult<ClinicianIntegrationModel>> GetClinician([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ForClinicianIntegrationQuery(clinicianId)));

    [SwaggerOperation(Summary = "Pushes every clinician's standing to HireHub now")]
    [HttpPost(PushPath)]
    [HasPermission(PermissionConstants.IntegrationManage)]
    public async Task<ActionResult<PushRunModel>> CreatePush()
        => Ok(await _mediator.Send(new PushNowIntegrationCommand()));
}
