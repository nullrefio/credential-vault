using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Skills checklists: the clinician rates and signs, a credentialer reviews")]
public class ChecklistController : AppControllerBase
{
    internal const string ControllerMainPath = "checklist";
    internal const string TemplatePath = "template";
    internal const string AnswersPath = "{checklistAssignmentId:guid}/answers";
    internal const string SubmissionPath = "{checklistAssignmentId:guid}/submission";
    internal const string ReviewPath = "{checklistAssignmentId:guid}/review";
    internal const string PdfPath = "{checklistAssignmentId:guid}/pdf";
    internal const string FindPath = "{checklistAssignmentId:guid}";

    public ChecklistController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "The current version of each checklist")]
    [HttpGet(TemplatePath)]
    [HasPermission(PermissionConstants.ChecklistView)]
    public async Task<ActionResult<ListItemsModel<ChecklistTemplateModel>>> GetTemplate()
        => Ok(await _mediator.Send(new TemplatesChecklistQuery()));

    [SwaggerOperation(Summary = "Admin: adds a checklist or writes its next version")]
    [HttpPut(TemplatePath)]
    [HasPermission(PermissionConstants.TemplateEdit)]
    public async Task<ActionResult<ChecklistTemplateModel>> UpdateTemplate([FromBody, Required] SaveChecklistTemplateModel model)
        => Ok(await _mediator.Send(new SaveTemplateChecklistCommand(model)));

    [SwaggerOperation(Summary = "A clinician's checklists, without the answers")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ListItemsModel<ChecklistAssignmentModel>>> Get([FromQuery, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetChecklistQuery(clinicianId)));

    [SwaggerOperation(Summary = "One checklist with its skills and answers")]
    [HttpGet(FindPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ChecklistAssignmentModel>> GetFind([FromRoute, Required] Guid checklistAssignmentId)
        => Ok(await _mediator.Send(new FindChecklistQuery(checklistAssignmentId)));

    [SwaggerOperation(Summary = "Sends a checklist to a clinician")]
    [HttpPost]
    [HasPermission(PermissionConstants.ChecklistAssign)]
    public async Task<ActionResult<ChecklistAssignmentModel>> Create([FromBody, Required] AssignChecklistModel model)
        => Ok(await _mediator.Send(new CreateChecklistCommand(model)));

    [SwaggerOperation(Summary = "The clinician saves answers so far")]
    [HttpPut(AnswersPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ChecklistAssignmentModel>> UpdateAnswers([FromRoute, Required] Guid checklistAssignmentId, [FromBody, Required] SaveChecklistAnswersModel model)
    {
        model.ChecklistAssignmentId = checklistAssignmentId;
        return Ok(await _mediator.Send(new SaveAnswersChecklistCommand(model)));
    }

    [SwaggerOperation(Summary = "The clinician signs and submits a complete checklist")]
    [HttpPost(SubmissionPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ChecklistAssignmentModel>> CreateSubmission([FromRoute, Required] Guid checklistAssignmentId, [FromBody, Required] SubmitChecklistModel model)
    {
        model.ChecklistAssignmentId = checklistAssignmentId;
        return Ok(await _mediator.Send(new SubmitChecklistCommand(model)));
    }

    [SwaggerOperation(Summary = "A credentialer accepts a submitted checklist or sends it back with a note")]
    [HttpPost(ReviewPath)]
    [HasPermission(PermissionConstants.ChecklistReview)]
    public async Task<ActionResult<ChecklistAssignmentModel>> CreateReview([FromRoute, Required] Guid checklistAssignmentId, [FromBody, Required] ReviewChecklistModel model)
    {
        model.ChecklistAssignmentId = checklistAssignmentId;
        return Ok(await _mediator.Send(new ReviewChecklistCommand(model)));
    }

    [SwaggerOperation(Summary = "The checklist with its signature block, as a PDF")]
    [HttpGet(PdfPath)]
    [Produces("application/pdf")]
    [HasPermission(PermissionConstants.ChecklistView)]
    public async Task<IActionResult> GetPdf([FromRoute, Required] Guid checklistAssignmentId)
    {
        var file = await _mediator.Send(new PdfChecklistQuery(checklistAssignmentId));
        return File(file.Bytes, file.ContentType, file.FileName);
    }
}
