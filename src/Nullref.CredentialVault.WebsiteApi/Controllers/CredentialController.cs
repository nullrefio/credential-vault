using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

/// <summary>
/// Credentials. Status is derived and never accepted from a caller. A clinician may manage their own; the service decides
/// between staff (with a role) and the clinician themselves, so these actions skip the controller permission on purpose.
/// </summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Credentials")]
public class CredentialController : AppControllerBase
{
    internal const string ControllerMainPath = "credential";
    internal const string CredentialPath = "{credentialId:guid}";

    public CredentialController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists credentials with filters (type, status, expiring within N days) and paging")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<PaginatedResponseModel<CredentialModel>>> Get([FromQuery, Required] CredentialListQueryModel model)
        => Ok(await _mediator.Send(new GetCredentialQuery(model)));

    [SwaggerOperation(Summary = "Gets one credential")]
    [HttpGet(CredentialPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<CredentialModel>> GetCredential([FromRoute, Required] Guid credentialId)
        => Ok(await _mediator.Send(new FindCredentialQuery(credentialId)));

    [SwaggerOperation(Summary = "Adds a credential; it starts Unverified")]
    [HttpPost]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<CredentialModel>> Create([FromBody, Required] CreateCredentialModel model)
        => Ok(await _mediator.Send(new CreateCredentialCommand(model)));

    [SwaggerOperation(Summary = "Updates a credential; changing its number, issuer or dates queues a new verification")]
    [HttpPut]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<CredentialModel>> Update([FromBody, Required] UpdateCredentialModel model)
        => Ok(await _mediator.Send(new UpdateCredentialCommand(model)));

    [SwaggerOperation(Summary = "Removes a credential")]
    [HttpDelete(CredentialPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult> Delete([FromRoute, Required] Guid credentialId)
    {
        await _mediator.Send(new DeleteCredentialCommand(credentialId));
        return NoContent();
    }
}
