namespace Nullref.CredentialVault.Infrastructure;

/// <summary>The <c>Screening</c> configuration section: how to reach the background check and drug screen vendor. Empty until an account exists.</summary>
public class ScreeningSettings
{
    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The vendor's package identifiers by kind, as the account defines them.</summary>
    public string BackgroundCheckPackage { get; set; } = string.Empty;

    public string DrugScreenPackage { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
