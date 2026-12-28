namespace Nullref.CredentialVault.Infrastructure;

/// <summary>The <c>Nursys</c> configuration section: how to reach NCSBN's Nursys. Empty until the agency is enrolled.</summary>
public class NursysSettings
{
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The institution code NCSBN issues when an organisation enrolls for e-Notify.</summary>
    public string InstitutionCode { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(InstitutionCode) && !string.IsNullOrWhiteSpace(ApiKey);
}
