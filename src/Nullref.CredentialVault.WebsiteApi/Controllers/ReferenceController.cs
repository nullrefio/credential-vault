using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("References")]
public class ReferenceController : AppControllerBase
{
    internal const string ControllerMainPath = "reference";
    internal const string ClinicianPath = "clinician/{clinicianId:guid}";
    internal const string VerifyPath = "{referenceRequestId:guid}/verify";
    internal const string FormPath = "form/{token}";
    internal const string SubmitPath = "form";

    public ReferenceController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "A clinician's reference requests (staff, or the clinician themselves)")]
    [HttpGet(ClinicianPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<ReferenceRequestModel>>> GetForClinician([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ForClinicianReferenceQuery(clinicianId)));

    [SwaggerOperation(Summary = "Requests a reference: stores a hashed token and emails the referee a private link")]
    [HttpPost]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ReferenceRequestModel>> Create([FromBody, Required] CreateReferenceRequestModel model)
        => Ok(await _mediator.Send(new RequestReferenceCommand(model)));

    [SwaggerOperation(Summary = "Marks a received reference verified")]
    [HttpPut(VerifyPath)]
    [HasPermission(PermissionConstants.ReferenceVerify)]
    public async Task<ActionResult<ReferenceRequestModel>> UpdateVerify([FromRoute, Required] Guid referenceRequestId)
        => Ok(await _mediator.Send(new MarkVerifiedReferenceCommand(referenceRequestId)));

    [SwaggerOperation(Summary = "What the referee sees at their private link; one 401 for any bad token")]
    [HttpGet(FormPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.TokenPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ReferenceFormModel>> GetForm([FromRoute, Required] string token)
        => Ok(await _mediator.Send(new FormReferenceQuery(token)));

    [SwaggerOperation(Summary = "The referee's answers (or a decline); a link works once")]
    [HttpPost(SubmitPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.TokenPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult> CreateNoReturnResponse([FromBody, Required] SubmitReferenceModel model)
    {
        await _mediator.Send(new SubmitReferenceCommand(model));
        return NoContent();
    }
}
