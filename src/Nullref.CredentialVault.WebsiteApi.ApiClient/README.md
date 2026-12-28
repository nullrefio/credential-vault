# Nullref.CredentialVault.WebsiteApi.ApiClient

A typed .NET client for the Credential Vault REST API, generated from the committed contract (`Website/openapi.json`).

**Status: scaffold only.** `model.g.cs` does not exist yet because nothing was ever built: no .NET SDK was available when this was written. Nothing in this package has been compiled.

## Finish it (needs a machine with the SDK)

1. Add the generation to `WebsiteApi.Tests/ApiSpecTest.cs` (Debug branch), after the swagger file is written:
   ```csharp
   await new ClientGenerator().Generate(new ClientConfig
   {
       DefaultNamespace = "Nullref.CredentialVault.WebsiteApi.ApiClient",
       SwaggerFile = swaggerFile,
       GeneratedFile = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(swaggerFile))!, "Nullref.CredentialVault.WebsiteApi.ApiClient", "model.g.cs"),
   });
   ```
2. Run the tests in Debug. Check `model.g.cs` for ugly method names (fix with `[SwaggerOperation(OperationId = ...)]` in the API, not by editing the file) and commit it.
3. Add one `partial class XxxClient` per generated client (Auth, Brand, Clinician, Credential, CredentialDocument, Verification, ExclusionCheck, Alert, Reference, Packet), each with `UpdateJsonSerializerSettings` (`settings.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb)`) and a `PrepareRequest` that applies `TemplateAuthorization` and `TemplateRequestHeaders`.
4. Add a facade (`CredentialVaultClient`), an `AddCredentialVaultClient` DI extension, and a reflection test that every generated client derives from `ClientBase`.
5. Add the project to `CredentialVault.slnx`, add `NodaTime`, `NodaTime.Serialization.SystemTextJson`, `System.ComponentModel.Annotations` and `System.Text.Json` to `Directory.Packages.props` if missing, and pack (copy the nupkg to `C:\code\nullref-nuget`).

## The job board badge

Most endpoints take a signed-in user's JWT. The badge uses the server-to-server one instead: `GET api/v1/standing/npi/{npi}` (tag `Standing`), authenticated by an `X-Api-Key` header rather than a token. It returns `CredentialStanding` (`Incomplete`, `Verified`, `Expiring`, `Blocked`) with counts, and nothing identifying. The key comes from the deploy environment (`PARTNER_JOBBOARD_KEY`). With this client, put it in `TemplateRequestHeaders["X-Api-Key"]` (step 3 above builds that dictionary into `PrepareRequest`) and leave `TemplateAuthorization` empty. A 404 means the vault does not hold that NPI; treat it as "no badge", not as an error.
