using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Messages")]
public class MessageController : AppControllerBase
{
    internal const string ControllerMainPath = "message";
    internal const string CountsPath = "counts";
    internal const string MessagePath = "{messageId:guid}";

    public MessageController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists the emails and texts that were sent or are waiting, newest first")]
    [HttpGet]
    [HasPermission(PermissionConstants.MessageView)]
    public async Task<ActionResult<PaginatedResponseModel<MessageModel>>> Get([FromQuery, Required] MessageQueryModel model)
        => Ok(await _mediator.Send(new GetMessageQuery(model)));

    [SwaggerOperation(Summary = "Counts messages by status")]
    [HttpGet(CountsPath)]
    [HasPermission(PermissionConstants.MessageView)]
    public async Task<ActionResult<MessageCountsModel>> GetCounts()
        => Ok(await _mediator.Send(new CountsMessageQuery()));

    [SwaggerOperation(Summary = "Gets one message with its rendered text")]
    [HttpGet(MessagePath)]
    [HasPermission(PermissionConstants.MessageView)]
    public async Task<ActionResult<MessageModel>> GetMessage([FromRoute, Required] Guid messageId)
        => Ok(await _mediator.Send(new FindMessageQuery(messageId)));

    [SwaggerOperation(Summary = "Sends a one-off email or text to a clinician, from a template or in the sender's own words")]
    [HttpPost]
    [HasPermission(PermissionConstants.MessageSend)]
    public async Task<ActionResult<MessageSendResultModel>> Create([FromBody, Required] CreateMessageModel model)
        => Ok(await _mediator.Send(new CreateMessageCommand(model)));
}

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Message templates")]
public class MessageTemplateController : AppControllerBase
{
    internal const string ControllerMainPath = "message-template";
    internal const string PreviewPath = "preview";

    public MessageTemplateController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Lists the message templates (Admin)")]
    [HttpGet]
    [HasPermission(PermissionConstants.TemplateEdit)]
    public async Task<ActionResult<ListItemsModel<MessageTemplateModel>>> Get()
        => Ok(await _mediator.Send(new TemplatesMessageQuery()));

    [SwaggerOperation(Summary = "Changes the words of a template (Admin); its key and placeholders are fixed")]
    [HttpPut]
    [HasPermission(PermissionConstants.TemplateEdit)]
    public async Task<ActionResult<MessageTemplateModel>> Update([FromBody, Required] UpdateMessageTemplateModel model)
        => Ok(await _mediator.Send(new UpdateTemplateMessageCommand(model)));

    [SwaggerOperation(Summary = "Shows a template filled with sample values, and can email the preview to the caller (Admin)")]
    [HttpPost(PreviewPath)]
    [HasPermission(PermissionConstants.TemplateEdit)]
    public async Task<ActionResult<MessagePreviewModel>> CreatePreview([FromBody, Required] PreviewMessageTemplateModel model)
        => Ok(await _mediator.Send(new PreviewTemplateMessageCommand(model)));
}

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Contact preferences")]
public class ContactPreferenceController : AppControllerBase
{
    internal const string ControllerMainPath = "contact-preference";

    public ContactPreferenceController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    // Self-service: the clinician reads and changes their own; the service decides (staff, or the clinician themselves).
    [SwaggerOperation(Summary = "Gets how a clinician may be contacted (staff, or the clinician themselves)")]
    [HttpGet]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ContactPreferenceModel>> Get([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ContactPreferenceMessageQuery(clinicianId)));

    [SwaggerOperation(Summary = "Changes how a clinician may be contacted. Only the clinician can agree to texts; staff can switch them off")]
    [HttpPut]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<ContactPreferenceModel>> Update([FromRoute, Required] Guid clinicianId, [FromBody, Required] UpdateContactPreferenceModel model)
    {
        model.ClinicianId = clinicianId;
        return Ok(await _mediator.Send(new UpdateContactPreferenceMessageCommand(model)));
    }
}
