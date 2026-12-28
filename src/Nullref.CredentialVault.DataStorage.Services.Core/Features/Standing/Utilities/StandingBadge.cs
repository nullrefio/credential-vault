using System.Globalization;
using System.Security;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Models;
using Nullref.CredentialVault.Integrations.Hirehub.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Utilities;

/// <summary>
/// The "Verified by Credential Vault" badge another system shows on a profile. Only a clinician who stands <b>Verified</b> (or Verified and
/// expiring soon) gets one; for anyone else there is no badge, so the badge never says anything about someone who is not cleared.
/// </summary>
public static class StandingBadge
{
    // TODO(sim): the job board has not added this badge to its profile page; that change goes in the job board's own repository.

    public static bool Qualifies(StandingModel standing) => standing.Standing is CredentialStanding.Verified or CredentialStanding.Expiring;

    /// <summary>The badge as an SVG document, or null when the clinician does not qualify.</summary>
    public static string? Render(StandingModel standing)
    {
        if (!Qualifies(standing)) return null;

        var date = standing.AsOfTimestamp.Date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        var text = SecurityElement.Escape($"Verified by Credential Vault · as of {date}");
        var width = 70 + text.Length * 6;
        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="28" role="img" aria-label="{text}">
              <title>{text}</title>
              <rect width="{width}" height="28" rx="6" fill="#17704a"/>
              <text x="12" y="19" font-family="Verdana,Geneva,sans-serif" font-size="13" fill="#ffffff">&#x2713;</text>
              <text x="30" y="19" font-family="Verdana,Geneva,sans-serif" font-size="11" fill="#ffffff">{text}</text>
            </svg>
            """;
    }
}
