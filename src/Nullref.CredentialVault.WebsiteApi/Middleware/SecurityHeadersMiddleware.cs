namespace Nullref.CredentialVault.WebsiteApi.Middleware;

/// <summary>
/// Owns every global response header (standards.md section 21). The API serves JSON only, so the policy is the strictest one:
/// nothing may be framed, sniffed, or loaded from anywhere. Swagger UI (Development only) needs inline script, so the
/// content-security-policy is not applied to <c>/api/swagger</c>.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next.ThrowIfArgumentNull();
    }

    public Task Invoke(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            headers["Cross-Origin-Resource-Policy"] = "same-site";

            if (!context.Request.Path.StartsWithSegments("/api/swagger"))
                headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

            return Task.CompletedTask;
        });

        return _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        => app.UseMiddleware<SecurityHeadersMiddleware>();
}
