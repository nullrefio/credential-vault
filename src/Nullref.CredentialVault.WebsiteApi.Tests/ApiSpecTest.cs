using Nullref.Common.SwaggerGeneration;

namespace Nullref.CredentialVault.WebsiteApi.Tests;

/// <summary>
/// Keeps the committed API contract, <c>Nullref.CredentialVault.Website/openapi.json</c> (the website's TypeScript types are
/// generated from it), in step with the code (standards.md section 16).
/// </summary>
/// <remarks>
/// <b>Debug</b>: regenerates the file from the running API whenever it differs, so running the tests after changing an
/// endpoint produces the new contract; commit it in the same change. <b>Release / CI</b>: never writes; fails if the
/// committed file is stale. The file ships as a placeholder <c>{}</c> until the first Debug run on a machine with the SDK.
/// </remarks>
public class ApiSpecTest : IClassFixture<CustomWebApplicationFactory>
{
    private const string SwaggerUrl = "api/swagger/v1/swagger.json";
    private readonly HttpClient _client;

    public ApiSpecTest(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task TheCommittedContract_IsCurrent()
    {
        var swaggerFile = LocateContract();

#if DEBUG
        var result = await new JsonGenerator().Generate(new JsonGeneratorConfiguration
        {
            Client = _client,
            SwaggerFile = swaggerFile,
            SwaggerUrl = SwaggerUrl,
        });
        Assert.True(true, result.WasOverwrite ? $"{swaggerFile} was regenerated - commit it." : "Contract unchanged.");

        // The .NET client for other systems (the job board) is generated from the same contract.
        var clientGenerator = new ClientGenerator();

        // The generator names an operation from its path, so GET checklist?clinicianId= and GET checklist/{id} collide. Rename the list one.
        clientGenerator.BeforeWrite += (_, e) => e.Contents = System.Text.RegularExpressions.Regex.Replace(e.Contents, @"ChecklistGetAsync\((System\.Guid )?clinicianId", "ChecklistListAsync($1clinicianId");
        await clientGenerator.Generate(new ClientConfig
        {
            DefaultNamespace = "Nullref.CredentialVault.WebsiteApi.ApiClient",
            SwaggerFile = swaggerFile,
            GeneratedFile = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(swaggerFile))!, "Nullref.CredentialVault.WebsiteApi.ApiClient", "model.g.cs"),
        });
        ApiClientSupportWriter.Write(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(swaggerFile))!, "Nullref.CredentialVault.WebsiteApi.ApiClient", "model.g.cs"));
#else
        var live = await _client.GetStringAsync(SwaggerUrl);
        var committed = await File.ReadAllTextAsync(swaggerFile);
        Assert.True(
            new JsonGenerator().IsSwaggerMatch(committed, live),
            $"{swaggerFile} is stale. Run the tests in Debug to regenerate it, then regenerate the website types and commit both.");
#endif
    }

    private static string LocateContract()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "Nullref.CredentialVault.Website", "openapi.json");
            if (File.Exists(candidate)) return candidate;
        }

        throw new FileNotFoundException("Could not find Nullref.CredentialVault.Website/openapi.json above " + AppContext.BaseDirectory);
    }
}
