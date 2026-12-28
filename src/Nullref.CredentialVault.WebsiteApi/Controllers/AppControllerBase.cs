using System.Net.Mime;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

/// <summary>
/// The base of every controller (standards.md section 15): the API-wide attributes, the logger and the mediator. An action is
/// one <c>_mediator.Send</c>; controllers never inject a service.
/// </summary>
/// <remarks>
/// Authenticated by default. The few anonymous actions (login, password reset, the referee form, the packet view) say
/// <c>[AllowAnonymous]</c> individually and are rate-limited. Controllers carry no caller id: <c>UserContextMiddleware</c>
/// lifts the bearer token's <c>NameIdentifier</c> onto <c>IUserContextService</c>.
/// </remarks>
[Authorize]
[ApiController]
[ApiVersion("1")]
[Consumes(MediaTypeNames.Application.Json)]
[Produces(MediaTypeNames.Application.Json)]
[ResponseCache(NoStore = true)]
public abstract class AppControllerBase : ControllerBase
{
    protected readonly ILogger _logger;
    protected readonly IMediator _mediator;

    protected AppControllerBase(ILoggerFactory loggerFactory, IMediator mediator)
    {
        _logger = loggerFactory.ThrowIfArgumentNull().CreateLogger(GetType().Name);
        _mediator = mediator.ThrowIfArgumentNull();
    }
}
