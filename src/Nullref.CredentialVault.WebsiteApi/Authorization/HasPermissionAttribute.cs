using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;

namespace Nullref.CredentialVault.WebsiteApi.Authorization;

/// <summary>
/// Passes when the caller is an active staff seat whose role holds <b>any</b> of the permissions (OR). The role is read from
/// the database on every call through <see cref="IPermissionService"/>, never from the token. A request with no valid token is
/// a 401; a signed-in caller without the permission (a clinician, a deactivated seat, a role that lacks it) is a 403, through
/// the exception middleware. The service layer repeats its own role check: this is the first gate, not the only one.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class HasPermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly PermissionConstants[] _permissions;

    public HasPermissionAttribute(params PermissionConstants[] permissions)
    {
        _permissions = permissions.ThrowIfArgumentNull();
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var permissions = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
        if (!await permissions.HasAny(_permissions))
            throw new ForbiddenException();
    }
}

/// <summary>
/// Marks an action that deliberately has no controller-level permission, so the convention test can tell it from a forgotten
/// one: sign-in and other anonymous routes, and routes a clinician may use on their own record, where the service decides
/// (staff with the right role, or the clinician themselves).
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class HasPermissionSkipValidateAttribute : Attribute
{
}
