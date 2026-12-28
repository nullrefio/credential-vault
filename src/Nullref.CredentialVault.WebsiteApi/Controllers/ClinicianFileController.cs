using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Clinician file as of a date")]
public class ClinicianFileController : AppControllerBase
{
    internal const string ControllerMainPath = "clinician";
    internal const string FilePath = "{clinicianId:guid}/file";
    internal const string PdfPath = "{clinicianId:guid}/file.pdf";

    public ClinicianFileController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Every credential as it stood at the end of a day, with its checks, evidence hashes, exclusion screening and references")]
    [HttpGet(FilePath)]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<ActionResult<ClinicianFileModel>> GetFile([FromRoute, Required] Guid clinicianId, [FromQuery, Required] ClinicianFileAsOfModel asOf)
        => Ok(await _mediator.Send(new GetClinicianFileQuery(new ClinicianFileQueryModel { ClinicianId = clinicianId, DaysAgo = asOf.DaysAgo })));

    [SwaggerOperation(Summary = "The same file as a PDF. Logged in the export log.")]
    [HttpGet(PdfPath)]
    [Produces("application/pdf")]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<ActionResult> GetFilePdf([FromRoute, Required] Guid clinicianId, [FromQuery, Required] ClinicianFileAsOfModel asOf)
    {
        var file = await _mediator.Send(new PdfClinicianFileQuery(new ClinicianFileQueryModel { ClinicianId = clinicianId, DaysAgo = asOf.DaysAgo }));
        return File(file.Bytes, file.ContentType, file.FileName);
    }
}
