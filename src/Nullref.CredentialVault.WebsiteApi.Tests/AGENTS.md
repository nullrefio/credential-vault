# AGENTS.md

## What this is

`Nullref.CredentialVault.WebsiteApi.Tests`: Controller integration tests and `ApiSpecTest`.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Layout

- `CustomWebApplicationFactory` boots the real `Program`/`Startup` against an in-memory `DataContext` and seeds its own small dataset (one brand, Admin and Viewer staff seats, two clinicians; all share the password `test-password-1`). It does **not** use MockData. It sets a test JWT key, an empty NpiData URL (so `NullNpiDataGateway`), and very high rate limits.
- `Controllers/IntegrationTestBase` signs in through the real login endpoint. `AuthControllerIT`, `AccessControlIT` (401 for every new route, 403 for a Viewer seat on Insights, integrations, keys and templates and for a clinician on staff routes, self-access rules, Viewer read-only) and `TokenLinkIT` (anonymous packet and referee routes; a wrong token gives 401).
- `ServiceInstallerTests` resolves every service the generated handlers inject, and checks the caller context is one instance per scope.
- `ApiSpecTest` writes (Debug) or checks (Release) `Nullref.CredentialVault.Website/openapi.json`. The file is a `{}` placeholder until the first Debug run on a machine with the SDK; commit what it generates.
- `AssemblyInfo` turns off test parallelisation (Serilog's static logger).

## Known gaps / verification status

- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
- Not covered: a full happy path for packets and references (needs a Verified credential, which needs the verification flow driven over HTTP), document upload/download, and the 429 behaviour of the rate limiter.
- Assumptions to check on first run: validation failures are asserted as 422 or 400; the login payload property names (`accessToken`, `role`, `userId`); generated MediatR handlers resolving concrete service classes.
