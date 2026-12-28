using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Queries;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Utilities;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

/// <summary>Server-to-server: other systems ask where a clinician stands. Not for browsers; no sign-in, an API key instead.</summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Clinician standing for partner systems")]
public class StandingController : AppControllerBase
{
    internal const string ControllerMainPath = "standing";
    internal const string NpiPath = "npi/{npi}";
    internal const string BadgePath = "npi/{npi}/badge.svg";

    public StandingController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    /// <remarks>
    /// <c>X-Api-Key</c> must match a configured partner key (<c>PartnerApi:Keys</c>); with none configured every call is a 401.
    /// 404 for an NPI the vault does not hold, 400 for one that is not a valid NPI.
    /// </remarks>
    [SwaggerOperation(Summary = "A clinician's standing by NPI: one word and counts, nothing identifying")]
    [HttpGet(NpiPath)]
    [AllowAnonymous]
    [ApiKey]
    [EnableRateLimiting(RateLimiterInstaller.PartnerPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<StandingModel>> GetByNpi([FromRoute, Required] string npi)
        => Ok(await _mediator.Send(new ByNpiStandingQuery(npi)));

    /// <remarks>
    /// Same key as the standing call. The badge is an SVG a partner fetches server to server and inlines on a profile page (a browser cannot
    /// send the key). 404 for an NPI the vault does not hold or for a clinician who is not Verified, so "no badge" is the only answer anyone
    /// else gets. Cached for 15 minutes.
    /// </remarks>
    [SwaggerOperation(Summary = "The \"Verified by Credential Vault\" badge for a clinician as SVG (404 when there is none)")]
    [HttpGet(BadgePath)]
    [AllowAnonymous]
    [ApiKey]
    [EnableRateLimiting(RateLimiterInstaller.PartnerPolicy)]
    [HasPermissionSkipValidate]
    [Produces("image/svg+xml")]
    public async Task<IActionResult> GetBadge([FromRoute, Required] string npi)
    {
        var standing = await _mediator.Send(new ByNpiStandingQuery(npi));
        var svg = StandingBadge.Render(standing);
        if (svg is null) return NotFound();

        Response.Headers.CacheControl = "private, max-age=900";
        return Content(svg, "image/svg+xml");
    }
}
