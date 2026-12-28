namespace Nullref.CredentialVault.Infrastructure;

/// <summary>The <c>Integrations</c> configuration section: switches for what this site sends to other systems on its own.</summary>
public class IntegrationsSettings
{
    /// <summary>Whether the monitoring sweep pushes clinicians' standing to HireHub. "Push now" works either way.</summary>
    public bool HirehubPushEnabled { get; set; } = true;
}
