# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.NpiData`: `INpiDataGateway` over `Nullref.NpiData.ApiClient`; never throws; null implementation for tests.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- `INpiDataGateway` (`GetRecord`, `ReadChanges`), `NpiDataGateway` over `NpiDataClient`, `NullNpiDataGateway` for tests, `AddNpiDataIntegration` installer (`NpiData:BaseUrl`; empty means the null gateway). Never throws. Endpoints and limits are in `../../docs/sources.md`.
- The mapping to `ProviderModel` was written from `model.g.cs` property names and has since been built. No name-only look-up exists on purpose.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
