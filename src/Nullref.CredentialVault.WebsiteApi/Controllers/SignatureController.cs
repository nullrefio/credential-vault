using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Electronic signatures")]
public class SignatureController : AppControllerBase
{
    internal const string ControllerMainPath = "signature";
    internal const string FcraPath = "fcra-disclosure";

    public SignatureController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "One signature record: who signed what, the words agreed to, the hash of the content and when")]
    [HttpGet("{signatureId:guid}")]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<SignatureModel>> Get([FromRoute, Required] Guid signatureId)
        => Ok(await _mediator.Send(new FindSignatureQuery(signatureId)));

    [SwaggerOperation(Summary = "The background check disclosure text and the clinician's signature on its current version")]
    [HttpGet(FcraPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<FcraDisclosureModel>> GetFcraDisclosure([FromQuery, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new FcraDisclosureSignatureQuery(clinicianId)));

    [SwaggerOperation(Summary = "The signed-in clinician signs the background check disclosure and authorization")]
    [HttpPost(FcraPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<SignatureModel>> CreateFcraDisclosure([FromBody, Required] SignModel model)
        => Ok(await _mediator.Send(new SignFcraDisclosureSignatureCommand(model)));
}
