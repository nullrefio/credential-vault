using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Services;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.WebsiteApi.Authorization;

/// <summary>
/// Server-to-server access for a partner system: the <c>X-Api-Key</c> header must match a key issued on the Integrations page (kept as a hash
/// in <c>partner_api_key</c>, revocable) or one of the configured <see cref="PartnerApiSettings.Keys"/>. No keys at all means no access. Both
/// sides are hashed before the comparison, which is fixed-time, and every configured key is checked so timing says nothing about which one was
/// close. A missing, wrong, revoked or too-short key is the same bare 401. Each accepted call is logged as an integration event.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class ApiKeyAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var settings = services.GetRequiredService<PartnerApiSettings>();
        var presented = context.HttpContext.Request.Headers[HeaderName].ToString();
        var kind = context.HttpContext.Request.Path.Value?.EndsWith("badge.svg", StringComparison.OrdinalIgnoreCase) == true ? "BadgeRead" : "StandingRead";
        var keys = services.GetRequiredService<IPartnerKeyService>();

        var partner = Match(settings, presented);
        if (partner is not null)
            await keys.RecordUse(partner, kind);
        else
            partner = await keys.Authenticate(presented, kind);

        if (partner is null)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        services.GetRequiredService<ILoggerFactory>()
            .CreateLogger<ApiKeyAttribute>()
            .LogInformation("Partner {Partner} authenticated with an API key.", partner);
    }

    /// <summary>The name of the partner whose configured key matches, or null. Exposed for tests.</summary>
    public static string? Match(PartnerApiSettings settings, string? presented)
    {
        if (string.IsNullOrEmpty(presented))
            return null;

        var presentedHash = SHA256.HashData(Encoding.UTF8.GetBytes(presented));
        string? matched = null;
        foreach (var candidate in settings.Keys)
        {
            if (candidate.Key is null || candidate.Key.Length < PartnerApiSettings.MinimumKeyLength)
                continue;

            var candidateHash = SHA256.HashData(Encoding.UTF8.GetBytes(candidate.Key));
            if (CryptographicOperations.FixedTimeEquals(presentedHash, candidateHash))
                matched ??= string.IsNullOrWhiteSpace(candidate.Name) ? "unnamed" : candidate.Name;
        }

        return matched;
    }
}
