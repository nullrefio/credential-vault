namespace Nullref.CredentialVault.Infrastructure;

/// <summary>The <c>Reports</c> configuration section.</summary>
public class ReportSettings
{
    /// <summary>Printed in the letterhead of every PDF. One agency per deployment.</summary>
    public string AgencyName { get; set; } = "Your agency";
}
