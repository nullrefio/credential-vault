namespace Nullref.CredentialVault.DataStorage.Services.Core;

/// <summary>
/// Where the current request came from, for the access log. Filled by the API's middleware once per request; empty in a background sweep or a test.
/// </summary>
public interface IRequestOrigin
{
    string? IpAddress { get; set; }
    string? UserAgent { get; set; }
}

[ScopedLifetime]
public class RequestOrigin : IRequestOrigin
{
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
