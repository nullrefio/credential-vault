using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.CredentialVault.WebsiteApi.Authorization;
using Nullref.CredentialVault.WebsiteApi.ServiceInstallers;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Commands;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Queries;

namespace Nullref.CredentialVault.WebsiteApi.Controllers;

/// <summary>
/// Sign-in, sign-out-free by design (tokens simply expire), and password reset for both kinds of login: staff seats and
/// clinicians. Every anonymous action here is rate-limited per client address.
/// </summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Authentication")]
public class AuthController : AppControllerBase
{
    internal const string ControllerMainPath = "auth";
    internal const string LoginPath = "login";
    internal const string MePath = "me";
    internal const string PasswordPath = "password";
    internal const string ForgotPasswordPath = "password/forgot";
    internal const string ResetPasswordPath = "password/reset";

    public AuthController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    [SwaggerOperation(Summary = "Signs a staff seat or a clinician in and returns a bearer token")]
    [HttpPost(LoginPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<TokenResultModel>> CreateLogin([FromBody, Required] LoginModel model)
        => Ok(await _mediator.Send(new LoginAuthCommand(model)));

    // Any signed-in caller may ask who they are; the service answers from the database, so a deactivated seat gets 401.
    [SwaggerOperation(Summary = "Gets the signed-in caller: role, display name, seat role and permissions")]
    [HttpGet(MePath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult<CurrentUserModel>> GetMe()
        => Ok(await _mediator.Send(new MeAuthQuery()));

    [SwaggerOperation(Summary = "Changes the caller's own password")]
    [HttpPut(PasswordPath)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult> UpdateNoReturnPassword([FromBody, Required] ChangePasswordModel model)
    {
        await _mediator.Send(new ChangePasswordAuthCommand(model));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Sends a password reset link; answers identically whether or not the address is on file")]
    [HttpPost(ForgotPasswordPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult> CreateNoReturnForgotPassword([FromBody, Required] ForgotPasswordModel model)
    {
        await _mediator.Send(new RequestResetPasswordCommand(model));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Sets a new password using a reset token")]
    [HttpPost(ResetPasswordPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HasPermissionSkipValidate]
    public async Task<ActionResult> CreateNoReturnResetPassword([FromBody, Required] ResetPasswordModel model)
    {
        await _mediator.Send(new ResetPasswordCommand(model));
        return NoContent();
    }
}
