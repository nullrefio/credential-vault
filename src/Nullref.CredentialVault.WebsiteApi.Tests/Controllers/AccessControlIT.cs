namespace Nullref.CredentialVault.WebsiteApi.Tests.Controllers;

/// <summary>
/// The access rules end to end: who gets 401, who gets 403, and who gets through. The service tests prove the rules in the
/// service layer; these prove the attributes and the middleware actually put them in front of every route.
/// </summary>
public class AccessControlIT : IntegrationTestBase
{
    public AccessControlIT(CustomWebApplicationFactory factory, ITestOutputHelper outputHelper) : base(factory, outputHelper) { }

    public static TheoryData<string> ProtectedGetRoutes =>
    [
        "clinician",
        "clinician/me",
        "alert",
        "brand",
        "packet/clinician/00000000-0000-0000-0000-000000000001",
        "reference/clinician/00000000-0000-0000-0000-000000000001",
        "credential",
        "staff",
        "standing/npi/1234567893",
        "insight/summary",
        "insight/at-risk",
        "insight/trend",
        "assignment",
        "facility",
        "requirement-set",
        "message",
        "message/counts",
        "message-template",
        "integration",
        "partner-key",
        "health-item-type",
        "compact-jurisdiction",
        "attestation",
        "checklist",
    ];

    /// <summary>Routes a Viewer seat can open the site for but is not allowed to use: Insights, integrations, keys and templates.</summary>
    public static TheoryData<string> ViewerForbiddenRoutes =>
    [
        "insight/summary",
        "insight/at-risk",
        "insight/trend",
        "integration",
        "partner-key",
        "message-template",
    ];

    /// <summary>Routes that are staff only: a clinician signed in to their own page gets 403, not data.</summary>
    public static TheoryData<string> ClinicianForbiddenRoutes =>
    [
        "insight/summary",
        "assignment",
        "facility",
        "message",
        "integration",
        "partner-key",
        "message-template",
    ];

    [Theory]
    [MemberData(nameof(ViewerForbiddenRoutes))]
    public async Task ViewerSeat_IsRefused403OnRestrictedRoutes(string route)
    {
        await SignInAsViewer();
        var response = await _client.GetAsync(BaseApiUrl + route);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ClinicianForbiddenRoutes))]
    public async Task Clinician_IsRefused403OnStaffRoutes(string route)
    {
        await SignInAsClinician();
        var response = await _client.GetAsync(BaseApiUrl + route);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ProtectedGetRoutes))]
    public async Task ProtectedRoutes_Are401WithoutAToken(string route)
    {
        SignOut();
        var response = await _client.GetAsync(BaseApiUrl + route);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ReportsTheSeatRoleAndPermissions_AndIsUnavailableAnonymously()
    {
        SignOut();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync($"{BaseApiUrl}auth/me")).StatusCode);

        await SignInAsViewer();
        var response = await _client.GetAsync($"{BaseApiUrl}auth/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("staff", me.GetProperty("role").GetString());
        Assert.Equal("Viewer", me.GetProperty("seatRole").GetString());
        var permissions = me.GetProperty("permissions").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains("ClinicianView", permissions);
        Assert.DoesNotContain("ClinicianEdit", permissions);
    }

    [Fact]
    public async Task AGarbageToken_Is401()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.jwt");
        var response = await _client.GetAsync($"{BaseApiUrl}clinician");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanListClinicians()
    {
        await SignInAsAdmin();
        var response = await _client.GetAsync($"{BaseApiUrl}clinician");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_CanReadButNotWrite()
    {
        await SignInAsViewer();

        var read = await _client.GetAsync($"{BaseApiUrl}clinician");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        var write = await _client.PostAsJsonAsync($"{BaseApiUrl}clinician", new
        {
            firstName = "New", lastName = "Person", email = "new.person@test.com", profession = "Physician", brandId = Guid.NewGuid(),
        });
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
    }

    [Fact]
    public async Task Viewer_CannotDeleteAClinician()
    {
        await SignInAsViewer();
        var response = await _client.DeleteAsync($"{BaseApiUrl}clinician/{_factory.OtherClinicianId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Brands_AreListedForStaff_AndRefusedForAClinician()
    {
        await SignInAsViewer();
        var staff = await _client.GetAsync($"{BaseApiUrl}brand");
        Assert.Equal(HttpStatusCode.OK, staff.StatusCode);
        var body = await staff.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Contains(body.GetProperty("items").EnumerateArray(), x => x.GetProperty("name").GetString() == "Test Brand");

        await SignInAsClinician();
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync($"{BaseApiUrl}brand")).StatusCode);
    }

    [Fact]
    public async Task Clinician_CannotListClinicians()
    {
        await SignInAsClinician();
        var response = await _client.GetAsync($"{BaseApiUrl}clinician");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Clinician_CanReadTheirOwnRecord()
    {
        await SignInAsClinician();

        var me = await _client.GetAsync($"{BaseApiUrl}clinician/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var byId = await _client.GetAsync($"{BaseApiUrl}clinician/{_factory.ClinicianId}");
        Assert.Equal(HttpStatusCode.OK, byId.StatusCode);
    }

    [Fact]
    public async Task Clinician_CannotReadSomeoneElsesRecord()
    {
        await SignInAsClinician();
        var response = await _client.GetAsync($"{BaseApiUrl}clinician/{_factory.OtherClinicianId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Clinician_CannotReachStaffOnlyAreas()
    {
        await SignInAsClinician();
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync($"{BaseApiUrl}alert")).StatusCode);
    }

    [Fact]
    public async Task APostWithAnEmptyBody_IsRejectedAsInvalid_NotAServerError()
    {
        await SignInAsAdmin();
        var response = await _client.PostAsJsonAsync($"{BaseApiUrl}clinician", new { });
        Assert.True(response.StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.BadRequest,
            $"Got {(int)response.StatusCode}");
    }
}
