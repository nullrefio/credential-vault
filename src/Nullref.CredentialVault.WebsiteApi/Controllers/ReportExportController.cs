using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Report exports")]
public class ReportExportController : AppControllerBase
{
    internal const string ControllerMainPath = "report-export";

    public ReportExportController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "The export log: every report, file and packet PDF downloaded, by whom, with the hash of the file. Admin only.")]
    [HttpGet]
    [HasPermission(PermissionConstants.StaffView)]
    public async Task<ActionResult<PaginatedResponseModel<ReportExportModel>>> Get([FromQuery, Required] ReportExportQueryModel model)
        => Ok(await _mediator.Send(new GetReportExportQuery(model)));
}
