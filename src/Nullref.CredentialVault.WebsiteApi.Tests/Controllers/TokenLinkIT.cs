namespace Nullref.CredentialVault.WebsiteApi.Tests.Controllers;

/// <summary>
/// The anonymous token links: the credential packet and the referee form. A wrong token must be a flat 401 that reveals
/// nothing, and nothing else here may be reachable without a login.
/// </summary>
public class TokenLinkIT : IntegrationTestBase
{
    public TokenLinkIT(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper) : base(factory, outputHelper) { }

    [Fact]
    public async Task APacketLink_WithAWrongToken_Is401_WithoutALogin()
    {
        SignOut();
        var response = await _client.GetAsync($"{BaseApiUrl}packet/this-is-not-a-real-token");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AReferenceForm_WithAWrongToken_Is401_WithoutALogin()
    {
        SignOut();
        var response = await _client.GetAsync($"{BaseApiUrl}reference/form/this-is-not-a-real-token");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ASubmittedReference_WithAWrongToken_Is401_NotAnAcceptedAnswer()
    {
        SignOut();
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}reference/form", new
        {
            token = "this-is-not-a-real-token", declined = false, relationship = "Colleague", rating = 5, comments = "Excellent clinician.",
        });
        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.UnprocessableEntity,
            $"Got {(int)response.StatusCode}");
    }

    /// <summary>
    /// A packet may only carry Verified or Expiring credentials. A brand-new credential is Unverified, so the API has to
    /// refuse it as a client error (4xx), never a 500, and must not hand back a link.
    /// </summary>
    [Fact]
    public async Task APacketOfAnUnverifiedCredential_IsRefusedAsAClientError()
    {
        await SignInAsAdmin();

        var credential = await _client.PostAsJsonAsync($"{BaseApiUrl}credential", new
        {
            clinicianId = _factory.ClinicianId, type = "StateLicense", issuingBody = "Test Board", issuingState = "TX",
            number = "TX-12345", expiryDate = "2099-01-01",
        });
        Assert.Equal(HttpStatusCode.OK, credential.StatusCode);
        var created = await credential.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var credentialId = created.GetProperty("credentialId").GetGuid();

        var packet = await _client.PostAsJsonAsync($"{BaseApiUrl}packet", new
        {
            clinicianId = _factory.ClinicianId, title = "Test packet", credentialIds = new[] { credentialId }, expiresInDays = 7,
        });

        Assert.InRange((int)packet.StatusCode, 400, 499);
    }
}
