namespace Nullref.CredentialVault.WebsiteApi.Tests.Controllers;

/// <summary>The partner key lifecycle end to end: issue, use, revoke, and who may do what.</summary>
public class PartnerKeyIT : IntegrationTestBase
{
    public PartnerKeyIT(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper) : base(factory, outputHelper) { }

    private sealed class Issued
    {
        public string? Key { get; set; }
        public IssuedDetails? Details { get; set; }
    }

    private sealed class IssuedDetails
    {
        public Guid PartnerApiKeyId { get; set; }
        public string? KeyPrefix { get; set; }
    }

    private async Task<Issued> IssueAsAdmin(string name)
    {
        await SignInAsAdmin();
        var response = await _client.PostAsJsonAsync(BaseApiUrl + "partner-key", new { name });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var issued = await response.Content.ReadFromJsonAsync<Issued>(JsonOptions);
        Assert.StartsWith("cvk_", issued!.Key);
        SignOut();
        return issued;
    }

    private Task<HttpResponseMessage> Standing(string? key, string suffix = "")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, BaseApiUrl + "standing/npi/1234567893" + suffix);
        if (key is not null) request.Headers.Add("X-Api-Key", key);
        return _client.SendAsync(request);
    }

    [Fact]
    public async Task AnIssuedKey_OpensTheStandingAndBadgeRoutes_UntilItIsRevoked()
    {
        var issued = await IssueAsAdmin("jobboard test");

        // Past the key check, an NPI the vault does not hold is a plain 404.
        Assert.Equal(HttpStatusCode.NotFound, (await Standing(issued.Key)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Standing(issued.Key, "/badge.svg")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Standing(null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Standing(issued.Key + "x")).StatusCode);

        await SignInAsAdmin();
        var revoked = await _client.PutAsync($"{BaseApiUrl}partner-key/{issued.Details!.PartnerApiKeyId}/revocation", null);
        Assert.Equal(HttpStatusCode.OK, revoked.StatusCode);
        SignOut();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Standing(issued.Key)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Standing(issued.Key, "/badge.svg")).StatusCode);
    }

    [Fact]
    public async Task TheListNeverShowsTheKey_OnlyItsFirstCharacters()
    {
        var issued = await IssueAsAdmin("list test");
        await SignInAsAdmin();
        var body = await (await _client.GetAsync(BaseApiUrl + "partner-key")).Content.ReadAsStringAsync();
        Assert.Contains(issued.Details!.KeyPrefix!, body);
        Assert.DoesNotContain(issued.Key!, body);
    }

    [Fact]
    public async Task OnlyAnAdminCanIssueOrRevoke_AndAViewerCannotEvenList()
    {
        await SignInAsViewer();
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsJsonAsync(BaseApiUrl + "partner-key", new { name = "nope" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync(BaseApiUrl + "partner-key")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.PutAsync($"{BaseApiUrl}partner-key/{Guid.NewGuid()}/revocation", null)).StatusCode);
        SignOut();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(BaseApiUrl + "partner-key")).StatusCode);
    }
}

/// <summary>The generated .NET client talks to the real API the way the job board will.</summary>
public class ApiClientIT : IntegrationTestBase
{
    public ApiClientIT(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper) : base(factory, outputHelper) { }

    [Fact]
    public async Task TheClient_WithAnIssuedKey_ReadsStandingAndBadge_AndTreatsAnUnknownNpiAsNoBadge()
    {
        await SignInAsAdmin();
        var issued = await (await _client.PostAsJsonAsync(BaseApiUrl + "partner-key", new { name = "client test" })).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var key = issued.GetProperty("key").GetString()!;
        SignOut();

        var vault = new Nullref.CredentialVault.WebsiteApi.ApiClient.CredentialVaultClient(_client.BaseAddress!.ToString(), _client);
        vault.UseApiKey(key);

        Assert.Null(await vault.Standing.GetStandingAsync("1234567893"));
        Assert.Null(await vault.Standing.GetBadgeSvgAsync("1234567893"));

        vault.UseApiKey("cvk_wrong-key-wrong-key-wrong-key-wrong");
        await Assert.ThrowsAnyAsync<Nullref.CredentialVault.WebsiteApi.ApiClient.ApiException>(() => vault.Standing.GetStandingAsync("1234567893"));
    }

    [Fact]
    public void EveryGeneratedClientDerivesFromClientBase()
    {
        var clients = typeof(Nullref.CredentialVault.WebsiteApi.ApiClient.ClientBase).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Client", StringComparison.Ordinal) && t.Name != "CredentialVaultClient").ToList();
        Assert.True(clients.Count > 20);
        Assert.All(clients, t => Assert.True(typeof(Nullref.CredentialVault.WebsiteApi.ApiClient.ClientBase).IsAssignableFrom(t), t.Name));
    }
}
