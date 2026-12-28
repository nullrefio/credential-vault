using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Verification")]
public class VerificationController : AppControllerBase
{
    internal const string ControllerMainPath = "verification";
    internal const string QueuePath = "queue";
    internal const string HistoryPath = "credential/{credentialId:guid}/history";
    internal const string AutomaticPath = "credential/{credentialId:guid}/automatic";

    public VerificationController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "The verification queue: credentials needing attention, soonest expiry first")]
    [HttpGet(QueuePath)]
    [HasPermission(PermissionConstants.VerificationView)]
    public async Task<ActionResult<PaginatedResponseModel<VerificationQueueItemModel>>> GetQueue([FromQuery, Required] VerificationQueueQueryModel model)
        => Ok(await _mediator.Send(new QueueVerificationQuery(model)));

    [SwaggerOperation(Summary = "A credential's verification history, newest first (staff, or the clinician it belongs to)")]
    [HttpGet(HistoryPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<VerificationModel>>> GetHistory([FromRoute, Required] Guid credentialId)
        => Ok(await _mediator.Send(new HistoryVerificationQuery(credentialId)));

    [SwaggerOperation(Summary = "Records a person's verification result with its evidence")]
    [HttpPost]
    [HasPermission(PermissionConstants.VerificationPerform)]
    public async Task<ActionResult<VerificationModel>> CreateRecord([FromBody, Required] RecordVerificationModel model)
        => Ok(await _mediator.Send(new RecordVerificationCommand(model)));

    [SwaggerOperation(Summary = "Tries the automated state-board check; nothing is written when no source can check it")]
    [HttpPost(AutomaticPath)]
    [HasPermission(PermissionConstants.VerificationPerform)]
    public async Task<ActionResult<AutomaticCheckResultModel>> CreateAutomaticCheck([FromRoute, Required] Guid credentialId)
        => Ok(await _mediator.Send(new RunAutomaticVerificationCommand(credentialId)));
}
