using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Audit-ready reports")]
public class ReportController : AppControllerBase
{
    internal const string ControllerMainPath = "report";

    public ReportController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Every credential as of a day, as CSV or PDF; logged in the export log")]
    [HttpGet("compliance")]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<IActionResult> GetCompliance([FromQuery, Required] ComplianceReportQueryModel query)
        => Send(await _mediator.Send(new ComplianceReportQuery(query)));

    [SwaggerOperation(Summary = "Credentials lapsed or lapsing within a number of days, as CSV or PDF; logged in the export log")]
    [HttpGet("expirations")]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<IActionResult> GetExpirations([FromQuery, Required] ExpirationReportQueryModel query)
        => Send(await _mediator.Send(new ExpirationsReportQuery(query)));

    [SwaggerOperation(Summary = "Every exclusion check in the window, as CSV or PDF; logged in the export log")]
    [HttpGet("exclusion-screening")]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<IActionResult> GetExclusionScreening([FromQuery, Required] WindowReportQueryModel query)
        => Send(await _mediator.Send(new ExclusionScreeningReportQuery(query)));

    [SwaggerOperation(Summary = "Every verification in the window, as CSV or PDF; logged in the export log")]
    [HttpGet("verification-activity")]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<IActionResult> GetVerificationActivity([FromQuery, Required] WindowReportQueryModel query)
        => Send(await _mediator.Send(new VerificationActivityReportQuery(query)));

    [SwaggerOperation(Summary = "Every packet view and download in the window, as CSV or PDF; logged in the export log")]
    [HttpGet("packet-access")]
    [HasPermission(PermissionConstants.ReportExport)]
    public async Task<IActionResult> GetPacketAccess([FromQuery, Required] WindowReportQueryModel query)
        => Send(await _mediator.Send(new PacketAccessReportQuery(query)));

    private FileContentResult Send(DataStorage.Services.Core.Features.Export.Utilities.ExportFile file) => File(file.Bytes, file.ContentType, file.FileName);
}
