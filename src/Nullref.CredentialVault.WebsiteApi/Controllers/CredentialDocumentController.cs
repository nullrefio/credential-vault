using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using System.Net.Mime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Credential documents")]
public class CredentialDocumentController : AppControllerBase
{
    internal const string ControllerMainPath = "credential-document";
    internal const string ClinicianPath = "clinician/{clinicianId:guid}";
    internal const string DocumentPath = "{credentialDocumentId:guid}";
    internal const string ContentPath = "{credentialDocumentId:guid}/content";

    public CredentialDocumentController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists a clinician's uploaded files (metadata only)")]
    [HttpGet(ClinicianPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<CredentialDocumentModel>>> GetForClinician([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ForClinicianCredentialDocumentQuery(clinicianId)));

    [SwaggerOperation(Summary = "Downloads a file's original bytes")]
    [HttpGet(ContentPath)]
    [Produces(MediaTypeNames.Application.Octet)]
    [HasPermissionSkipValidate]
    public async Task<IActionResult> GetContent([FromRoute, Required] Guid credentialDocumentId)
    {
        var content = await _mediator.Send(new ContentCredentialDocumentQuery(credentialDocumentId));
        return File(content.Content, content.ContentType, content.FileName);
    }

    /// <remarks>
    /// Multipart rather than base64, which would inflate a 10 MB scan by a third and push it through the JSON parser. The
    /// service takes bytes so it carries no ASP.NET Core dependency; the size limit here stops an enormous body buffering.
    /// </remarks>
    [SwaggerOperation(Summary = "Uploads a credential file (PDF or image, up to 10 MB)")]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(CredentialDocumentRules.MaxBytes + 1024 * 1024)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<CredentialDocumentModel>> UploadDocument([FromForm, Required] Guid clinicianId, [FromForm] Guid? credentialId, [Required] IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { errorMessage = "No file was uploaded." });

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);

        return Ok(await _mediator.Send(new UploadCredentialDocumentCommand(new UploadCredentialDocumentModel
        {
            ClinicianId = clinicianId,
            CredentialId = credentialId,
            FileName = Path.GetFileName(file.FileName),
            ContentType = file.ContentType,
            Content = stream.ToArray(),
        })));
    }

    [SwaggerOperation(Summary = "Deletes a file")]
    [HttpDelete(DocumentPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult> Delete([FromRoute, Required] Guid credentialDocumentId)
    {
        await _mediator.Send(new DeleteCredentialDocumentCommand(credentialDocumentId));
        return NoContent();
    }
}
