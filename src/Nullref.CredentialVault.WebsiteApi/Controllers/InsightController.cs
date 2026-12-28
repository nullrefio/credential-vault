using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Insights")]
public class InsightController : AppControllerBase
{
    internal const string ControllerMainPath = "insight";
    internal const string SummaryPath = "summary";
    internal const string AtRiskPath = "at-risk";
    internal const string TrendPath = "trend";

    public InsightController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Every dashboard figure for the last N days, with the window before for comparison")]
    [HttpGet(SummaryPath)]
    [HasPermission(PermissionConstants.InsightsView)]
    public async Task<ActionResult<InsightSummaryModel>> GetSummary([FromQuery, Required] InsightQueryModel model)
        => Ok(await _mediator.Send(new SummaryInsightQuery(model)));

    [SwaggerOperation(Summary = "The placements behind revenue at risk, largest first")]
    [HttpGet(AtRiskPath)]
    [HasPermission(PermissionConstants.InsightsView)]
    public async Task<ActionResult<ListItemsModel<AtRiskPlacementModel>>> GetAtRisk([FromQuery, Required] InsightQueryModel model)
        => Ok(await _mediator.Send(new AtRiskInsightQuery(model)));

    [SwaggerOperation(Summary = "One metric's daily snapshots over the last N weeks")]
    [HttpGet(TrendPath)]
    [HasPermission(PermissionConstants.InsightsView)]
    public async Task<ActionResult<InsightTrendModel>> GetTrend([FromQuery, Required] InsightTrendQueryModel model)
        => Ok(await _mediator.Send(new TrendInsightQuery(model)));
}
