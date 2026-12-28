namespace Nullref.CredentialVault.WebsiteApi.Tests.Controllers;

/// <summary>Sign-in for both kinds of login, and the middleware chain that turns the token into a caller identity.</summary>
public class AuthControllerIT : IntegrationTestBase
{
    public AuthControllerIT(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper) : base(factory, outputHelper) { }

    [Fact]
    public async Task StaffLogin_IssuesATokenWithTheStaffRole()
    {
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login",
            new { email = CustomWebApplicationFactory.AdminEmail, password = CustomWebApplicationFactory.SeededPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions);
        Assert.Equal("staff", token!.Role);
        Assert.False(string.IsNullOrWhiteSpace(token.AccessToken));
    }

    [Fact]
    public async Task ClinicianLogin_IssuesATokenWithTheClinicianRole_AndTheirId()
    {
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login",
            new { email = CustomWebApplicationFactory.ClinicianEmail, password = CustomWebApplicationFactory.SeededPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions);
        Assert.Equal("clinician", token!.Role);
        Assert.Equal(_factory.ClinicianId, token.UserId);
    }

    [Fact]
    public async Task Login_Is401ForAWrongPassword()
    {
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login",
            new { email = CustomWebApplicationFactory.AdminEmail, password = "not-the-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>An unknown address and a wrong password must be indistinguishable, or the endpoint confirms which addresses exist.</summary>
    [Fact]
    public async Task Login_AnswersAnUnknownAddressTheSameAsAWrongPassword()
    {
        var unknown = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login",
            new { email = "nobody@test.com", password = "whatever-123" });
        var wrong = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login",
            new { email = CustomWebApplicationFactory.AdminEmail, password = "whatever-123" });

        Assert.Equal(wrong.StatusCode, unknown.StatusCode);
        static string WithoutTraceId(string body) => System.Text.RegularExpressions.Regex.Replace(body, "\"traceId\":\"[^\"]*\"", "");
        Assert.Equal(WithoutTraceId(await wrong.Content.ReadAsStringAsync()), WithoutTraceId(await unknown.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Login_Is422ForAMalformedEmail()
    {
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/login",
            new { email = "not-an-email", password = CustomWebApplicationFactory.SeededPassword });

        Assert.True(response.StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.BadRequest,
            $"Expected a validation failure, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task ForgotPassword_AnswersTheSameForAKnownAndAnUnknownAddress()
    {
        var known = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/password/forgot", new { email = CustomWebApplicationFactory.AdminEmail });
        var unknown = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/password/forgot", new { email = "nobody@test.com" });

        Assert.Equal(known.StatusCode, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, known.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_WithAWrongToken_Is401()
    {
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}auth/password/reset",
            new { email = "nobody@test.com", token = "not-a-real-token", newPassword = "a-new-password-123" });

        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.UnprocessableEntity,
            $"Got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task EveryResponse_CarriesTheSecurityHeaders()
    {
        var response = await _client.GetAsync($"{BaseApiUrl}clinician");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
