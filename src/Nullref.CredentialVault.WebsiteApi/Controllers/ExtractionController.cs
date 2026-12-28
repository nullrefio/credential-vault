using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("What was read from an uploaded document, for a person to confirm")]
public class ExtractionController : AppControllerBase
{
    internal const string ControllerMainPath = "credential-document";
    internal const string ExtractionPath = "{credentialDocumentId:guid}/extraction";
    internal const string AcceptPath = "{credentialDocumentId:guid}/extraction/acceptance";
    internal const string DismissPath = "{credentialDocumentId:guid}/extraction/dismissal";

    public ExtractionController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "What the reader found in a document (not found for files uploaded before reading existed)")]
    [HttpGet(ExtractionPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ExtractionModel>> GetExtraction([FromRoute, Required] Guid credentialDocumentId)
        => Ok(await _mediator.Send(new FindExtractionQuery(credentialDocumentId)));

    [SwaggerOperation(Summary = "Confirms the values (as read or corrected): a credential is written, Unverified, and the document is attached to it")]
    [HttpPost(AcceptPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ExtractionModel>> CreateAcceptance([FromRoute, Required] Guid credentialDocumentId, [FromBody, Required] AcceptExtractionModel model)
    {
        model.CredentialDocumentId = credentialDocumentId;
        return Ok(await _mediator.Send(new AcceptExtractionCommand(model)));
    }

    [SwaggerOperation(Summary = "Chooses to type the values instead")]
    [HttpPut(DismissPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ExtractionModel>> UpdateDismissal([FromRoute, Required] Guid credentialDocumentId)
        => Ok(await _mediator.Send(new DismissExtractionCommand(credentialDocumentId)));
}
