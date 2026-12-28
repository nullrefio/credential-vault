namespace Nullref.CredentialVault.Infrastructure;

/// <summary>The <c>DocumentReading</c> configuration section: how to reach the service that reads text from an uploaded license or certificate. Empty until one exists.</summary>
public class DocumentReadingSettings
{
    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
