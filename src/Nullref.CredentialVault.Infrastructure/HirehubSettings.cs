namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The <c>Hirehub</c> configuration section. Off by default: nothing is sent until <see cref="Enabled"/> is true
/// and a token is set. The token is never committed; supply it through the environment or user secrets.
/// </summary>
public class HirehubSettings
{
    public const string DefaultBaseUrl = "https://integration.hirehub.cc";

    /// <summary>The kill switch. While false nothing leaves the building.</summary>
    public bool Enabled { get; set; }

    /// <summary>The API host only; the generated client's paths already carry <c>/api/v1</c>.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>The integration client's API token (<c>hh_...</c>). Empty in every committed file.</summary>
    public string ApiToken { get; set; } = string.Empty;

    /// <summary>How many clinicians a sync loads and sends per request (HireHub accepts at most 250).</summary>
    public int SyncBatchSize { get; set; } = 100;

    /// <summary>True only when the switch is on, a token is set and the base URL parses.</summary>
    public bool IsConfigured
        => Enabled
           && !string.IsNullOrWhiteSpace(ApiToken)
           && Uri.TryCreate(BaseUrl, UriKind.Absolute, out _);
}
