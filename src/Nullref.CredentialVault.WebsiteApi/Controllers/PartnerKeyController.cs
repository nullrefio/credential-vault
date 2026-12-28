using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Keys other systems use to ask where a clinician stands")]
public class PartnerKeyController : AppControllerBase
{
    internal const string ControllerMainPath = "partner-key";
    internal const string RevocationPath = "{partnerApiKeyId:guid}/revocation";

    public PartnerKeyController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "The keys: name, first characters, when each was last used and whether it is revoked (never the key itself)")]
    [HttpGet]
    [HasPermission(PermissionConstants.IntegrationView)]
    public async Task<ActionResult<PartnerKeyListModel>> GetKeys()
        => Ok(await _mediator.Send(new ListPartnerKeyQuery()));

    [SwaggerOperation(Summary = "Issues a key; the key is in the answer once and cannot be read again")]
    [HttpPost]
    [HasPermission(PermissionConstants.IntegrationManage)]
    public async Task<ActionResult<IssuedPartnerKeyModel>> CreateKey([FromBody, Required] IssuePartnerKeyModel model)
        => Ok(await _mediator.Send(new IssuePartnerKeyCommand(model)));

    [SwaggerOperation(Summary = "Revokes a key; it stops working at once")]
    [HttpPut(RevocationPath)]
    [HasPermission(PermissionConstants.IntegrationManage)]
    public async Task<ActionResult<PartnerKeyModel>> UpdateRevocation([FromRoute, Required] Guid partnerApiKeyId)
        => Ok(await _mediator.Send(new RevokePartnerKeyCommand(partnerApiKeyId)));
}
