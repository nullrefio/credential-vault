namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The <c>PartnerApi</c> configuration section: API keys for other systems (the job board, HireHub) that read a clinician's
/// standing server to server. Empty in every committed file, which switches the partner endpoints off (every call is a 401);
/// supply keys through the environment, e.g. <c>PartnerApi__Keys__0__Name=jobboard</c> and <c>PartnerApi__Keys__0__Key=...</c>.
/// </summary>
public class PartnerApiSettings
{
    /// <summary>Shorter keys are ignored, so a placeholder like "changeme" can never open the door.</summary>
    public const int MinimumKeyLength = 32;

    public List<PartnerApiKeySetting> Keys { get; set; } = [];
}

public class PartnerApiKeySetting
{
    /// <summary>Who holds the key. Logged when it is used; never the key itself.</summary>
    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;
}
