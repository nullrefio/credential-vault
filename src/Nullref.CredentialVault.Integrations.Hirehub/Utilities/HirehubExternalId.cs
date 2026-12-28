namespace Nullref.CredentialVault.Integrations.Hirehub.Utilities;

/// <summary>
/// The id HireHub knows a clinician by. HireHub scopes an external id to the integration client and the kind of record, so
/// the row's own <c>Id</c> is enough: stable, unique, and inside HireHub's rule of 1 to 100 characters from <c>A-Za-z0-9._:-</c>.
/// </summary>
public static class HirehubExternalId
{
    public static string For(Guid id) => id.ToString("D");
}
