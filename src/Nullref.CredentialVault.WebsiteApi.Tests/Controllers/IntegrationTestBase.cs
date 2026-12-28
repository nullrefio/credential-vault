namespace Nullref.CredentialVault.WebsiteApi.Tests.Controllers;

/// <summary>
/// Base class for controller integration tests: one <see cref="CustomWebApplicationFactory"/> (and therefore one seeded
/// in-memory database) per concrete test class, shared across that class's cases via <see cref="IClassFixture{TFixture}"/>.
/// </summary>
/// <remarks>
/// Signing in goes through the real login endpoint rather than minting a token in the test: that proves the whole chain
/// (login action, issued token, bearer scheme, the claim the middleware lifts onto the user context).
/// </remarks>
public abstract class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected const string BaseApiUrl = "api/v1/";

    protected static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    protected readonly CustomWebApplicationFactory _factory;
    protected readonly HttpClient _client;
    protected readonly ITestOutputHelper _outputHelper;

    protected IntegrationTestBase(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper)
    {
        _factory = factory;
        _outputHelper = outputHelper;
        _client = factory.CreateClient();
    }

    protected Task SignInAsAdmin() => SignIn(CustomWebApplicationFactory.AdminEmail);
    protected Task SignInAsViewer() => SignIn(CustomWebApplicationFactory.ViewerEmail);
    protected Task SignInAsClinician() => SignIn(CustomWebApplicationFactory.ClinicianEmail);

    /// <summary>Drops the bearer token, leaving the client anonymous.</summary>
    protected void SignOut() => _client.DefaultRequestHeaders.Authorization = null;

    protected async Task SignIn(string email)
    {
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login", new
        {
            email,
            password = CustomWebApplicationFactory.SeededPassword,
        });

        // A failure here is a broken fixture, not a failing assertion in the test that called it.
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Could not sign in as {email} ({(int)response.StatusCode}): {body}");
        }

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions);
        Assert.False(string.IsNullOrWhiteSpace(token?.AccessToken));
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
    }

    /// <summary>The login payload, read structurally so the tests fail if the wire contract changes shape.</summary>
    protected sealed class TokenResponse
    {
        public string? AccessToken { get; set; }
        public string? Role { get; set; }
        public Guid UserId { get; set; }
    }
}
