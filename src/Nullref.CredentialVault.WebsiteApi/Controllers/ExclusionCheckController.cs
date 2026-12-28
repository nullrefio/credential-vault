using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Exclusion checks")]
public class ExclusionCheckController : AppControllerBase
{
    internal const string ControllerMainPath = "exclusion-check";
    internal const string ClinicianPath = "clinician/{clinicianId:guid}";
    internal const string RunPath = "clinician/{clinicianId:guid}/run";
    internal const string ManualPath = "manual";

    public ExclusionCheckController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "The latest result per list for one clinician (staff, or the clinician themselves)")]
    [HttpGet(ClinicianPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<ExclusionCheckModel>>> GetLatest([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new LatestExclusionCheckQuery(clinicianId)));

    [SwaggerOperation(Summary = "Runs the exclusion checks now through NpiData")]
    [HttpPost(RunPath)]
    [HasPermission(PermissionConstants.ExclusionRun)]
    public async Task<ActionResult<ExclusionRunResultModel>> CreateRun([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new RunExclusionCheckCommand(clinicianId)));

    [SwaggerOperation(Summary = "Records a person's exclusion check for a clinician NpiData could not match")]
    [HttpPost(ManualPath)]
    [HasPermission(PermissionConstants.VerificationPerform)]
    public async Task<ActionResult<ExclusionCheckModel>> CreateManualCheck([FromBody, Required] RecordManualExclusionModel model)
        => Ok(await _mediator.Send(new RecordManualExclusionCheckCommand(model)));
}
