using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net.Mime;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Credential packets")]
public class PacketController : AppControllerBase
{
    internal const string ControllerMainPath = "packet";
    internal const string ClinicianPath = "clinician/{clinicianId:guid}";
    internal const string AccessPath = "{packetId:guid}/access";
    internal const string RevokePath = "{packetId:guid}/revoke";
    internal const string ViewPath = "{token}";
    internal const string PdfPath = "{packetId:guid}/pdf";
    internal const string PublicPdfPath = "{token}/pdf";
    internal const string DocumentPath = "{token}/document/{credentialDocumentId:guid}";

    public PacketController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "A clinician's packets, with view counts")]
    [HttpGet(ClinicianPath)]
    [HasPermission(PermissionConstants.PacketView)]
    public async Task<ActionResult<ListItemsModel<PacketModel>>> GetForClinician([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ForClinicianPacketQuery(clinicianId)));

    [SwaggerOperation(Summary = "Every view of a packet, newest first")]
    [HttpGet(AccessPath)]
    [HasPermission(PermissionConstants.PacketView)]
    public async Task<ActionResult<ListItemsModel<PacketAccessModel>>> GetAccessLog([FromRoute, Required] Guid packetId)
        => Ok(await _mediator.Send(new AccessLogPacketQuery(packetId)));

    [SwaggerOperation(Summary = "Builds a packet from verified credentials; the response carries the link token once")]
    [HttpPost]
    [HasPermission(PermissionConstants.PacketCreate)]
    public async Task<ActionResult<CreatedPacketModel>> Create([FromBody, Required] CreatePacketModel model)
        => Ok(await _mediator.Send(new CreatePacketCommand(model)));

    [SwaggerOperation(Summary = "Closes a packet link immediately")]
    [HttpPut(RevokePath)]
    [HasPermission(PermissionConstants.PacketRevoke)]
    public async Task<ActionResult<PacketModel>> UpdateRevoke([FromRoute, Required] Guid packetId)
        => Ok(await _mediator.Send(new RevokePacketCommand(packetId)));

    /// <remarks>
    /// Anonymous and rate-limited: the facility has no account. Wrong, expired and revoked tokens all answer 401 with the
    /// same body. The client address and user agent are read here (the service layer has no HttpContext) and logged with the
    /// view.
    /// </remarks>
    [SwaggerOperation(Summary = "Opens a packet by its link token and logs the view")]
    [HttpGet(ViewPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.TokenPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<PublicPacketModel>> GetPublic([FromRoute, Required] string token)
    {
        var agent = Request.Headers.UserAgent.ToString();
        return Ok(await _mediator.Send(new ViewPacketQuery(new ViewPacketModel
        {
            Token = token,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = string.IsNullOrWhiteSpace(agent) ? null : agent[..Math.Min(agent.Length, DbEntity.PacketAccess.MaxLengthValues.UserAgent)],
        })));
    }

    [SwaggerOperation(Summary = "A packet as a PDF with a verification record per credential; logged in the export log")]
    [HttpGet(PdfPath)]
    [Produces("application/pdf")]
    [HasPermission(PermissionConstants.PacketView)]
    public async Task<IActionResult> GetPdf([FromRoute, Required] Guid packetId)
    {
        var file = await _mediator.Send(new PdfPacketQuery(packetId));
        return File(file.Bytes, file.ContentType, file.FileName);
    }

    /// <remarks>Anonymous and rate-limited like the page. Logged as a view of the packet.</remarks>
    [SwaggerOperation(Summary = "The packet PDF for the holder of a link, logged as a view")]
    [HttpGet(PublicPdfPath)]
    [Produces("application/pdf")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.TokenPolicy)]
    [HasPermissionSkipValidate]
    public async Task<IActionResult> GetPublicPdf([FromRoute, Required] string token)
    {
        var agent = Request.Headers.UserAgent.ToString();
        var file = await _mediator.Send(new PublicPdfPacketQuery(new ViewPacketModel
        {
            Token = token,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = string.IsNullOrWhiteSpace(agent) ? null : agent[..Math.Min(agent.Length, DbEntity.PacketAccess.MaxLengthValues.UserAgent)],
        }));
        return File(file.Bytes, file.ContentType, file.FileName);
    }

    /// <remarks>Anonymous and rate-limited like the page. Only when the packet was built with evidence; each download is logged.</remarks>
    [SwaggerOperation(Summary = "Downloads one evidence file of a packet and logs the download")]
    [HttpGet(DocumentPath)]
    [Produces(MediaTypeNames.Application.Octet)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.TokenPolicy)]
    [HasPermissionSkipValidate]
    public async Task<IActionResult> GetDocument([FromRoute, Required] string token, [FromRoute, Required] Guid credentialDocumentId)
    {
        var agent = Request.Headers.UserAgent.ToString();
        var content = await _mediator.Send(new DocumentPacketQuery(new DownloadPacketDocumentModel
        {
            Token = token,
            CredentialDocumentId = credentialDocumentId,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = string.IsNullOrWhiteSpace(agent) ? null : agent[..Math.Min(agent.Length, DbEntity.PacketAccess.MaxLengthValues.UserAgent)],
        }));
        return File(content.Content, content.ContentType, content.FileName);
    }
}
