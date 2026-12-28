using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Attestations a clinician reads and signs")]
public class AttestationController : AppControllerBase
{
    internal const string ControllerMainPath = "attestation";
    internal const string TemplatePath = "template";
    internal const string SignPath = "signature";
    internal const string RequestPath = "request";

    public AttestationController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Every attestation, including retired ones")]
    [HttpGet(TemplatePath)]
    [HasPermission(PermissionConstants.ChecklistView)]
    public async Task<ActionResult<ListItemsModel<AttestationTemplateModel>>> GetTemplate()
        => Ok(await _mediator.Send(new TemplatesAttestationQuery()));

    [SwaggerOperation(Summary = "Admin: adds or rewrites an attestation; new wording asks clinicians to sign again")]
    [HttpPut(TemplatePath)]
    [HasPermission(PermissionConstants.TemplateEdit)]
    public async Task<ActionResult<AttestationTemplateModel>> UpdateTemplate([FromBody, Required] SaveAttestationTemplateModel model)
        => Ok(await _mediator.Send(new SaveTemplateAttestationCommand(model)));

    [SwaggerOperation(Summary = "The active attestations with where a clinician stands on each")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<ClinicianAttestationModel>>> Get([FromQuery, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetAttestationQuery(clinicianId)));

    [SwaggerOperation(Summary = "The clinician signs an attestation; a CompetencyAttestation goes on file")]
    [HttpPost(SignPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ClinicianAttestationModel>> CreateSignature([FromBody, Required] SignAttestationModel model)
        => Ok(await _mediator.Send(new SignAttestationCommand(model)));

    [SwaggerOperation(Summary = "Asks a clinician to read and sign an attestation")]
    [HttpPost(RequestPath)]
    [HasPermission(PermissionConstants.ChecklistAssign)]
    public async Task<ActionResult<ClinicianAttestationModel>> CreateRequest([FromBody, Required] RequestAttestationModel model)
        => Ok(await _mediator.Send(new RequestAttestationCommand(model)));
}
