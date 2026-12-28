# AGENTS.md

## What this is

`src/` holds **Nullref.CredentialVault**: a .NET 10 backend (EF Core / PostgreSQL, feature-sliced services, a REST API) and a React website. It verifies and monitors clinician credentials and produces a shareable credential packet. It is a proof of concept, not a live service.

**The coding standard is `C:\code\standards.md`.** The reference layout is the reference solution. Do not invent new structure; follow the standard and record deviations here. If the plan and the standard disagree, stop and ask.

> **Use only `Nullref.*` and public packages.**

## Projects

| Project | Role |
|---|---|
| `Nullref.CredentialVault.Domain.Types` | Every `...Constants` enum and `DatabaseConstantValues`. No dependencies. |
| `Nullref.CredentialVault.Infrastructure` | Cross-cutting code with no EF dependency. |
| `Nullref.CredentialVault.Infrastructure.Tests` | Unit tests for Infrastructure. |
| `Nullref.CredentialVault.DataStorage` | Entities, configurations, `DataContext`, `SCHEMA.md`. |
| `Nullref.CredentialVault.DataStorage.Migrations` | Design-time host, migrations and the runner. |
| `Nullref.CredentialVault.DataStorage.Services.Core` | Feature slices, `ServiceBase`, `RecurringJobs/`. |
| `Nullref.CredentialVault.DataStorage.Services.Core.Tests` | Service tests over in-memory `DataContext`. |
| `Nullref.CredentialVault.Integrations.NpiData` | `INpiDataGateway` over `Nullref.NpiData.ApiClient`; never throws; null implementation for tests. |
| `Nullref.CredentialVault.Integrations.Licensing` | `ILicenseVerifier` implementations: `ManualLicenseVerifier`, `NpiDataLicenseVerifier`, later `NursysLicenseVerifier`. |
| `Nullref.CredentialVault.Integrations.Hirehub` | Pushes credential status to HireHub candidates (phase 4). |
| `Nullref.CredentialVault.Integrations.Vms` | `IVmsConnector`: sends a Ready assignment's packet to a facility's vendor management system and reads its status (real adapter takes nothing, simulated one for demo clinicians). |
| `Nullref.CredentialVault.Integrations.Messaging` | `IEmailSender` / `ISmsSender`: real (SMTP, Twilio), simulated and dispatcher classes; never throws. |
| `Nullref.CredentialVault.DataStorage.Migrations.Tests` | Data-migration runner and seed steps. |
| `Nullref.CredentialVault.Integrations.Screening` | `IScreeningVendor` (background check and drug screen): `CheckrScreeningVendor` (real adapter, answers NotConfigured), `SimulatedScreeningVendor`, `[ScopedLifetime]` dispatcher `ScreeningVendor`; never throws. Tested through Services.Core.Tests. |
| `Nullref.CredentialVault.Integrations.DocumentReading` | `IDocumentExtractor` (read a license, certificate or immunization record): `DocuparseDocumentExtractor` (real adapter, answers NotConfigured), `SimulatedDocumentExtractor` (reads demo file names such as `license-TX-RN-123456-2027-08-31.pdf` and `bls-2027-03-01.pdf`, demo clinicians only), `[ScopedLifetime]` dispatcher `DocumentExtractor` (`Simulation:DocumentReading`); never throws. Tested through Services.Core.Tests. |
| `Nullref.CredentialVault.Integrations.Messaging.Tests` | Dispatcher, simulated-delivery and segment tests. |
| `Nullref.CredentialVault.MockData` | Seeded demo clinicians and credentials. |
| `Nullref.CredentialVault.MockData.TestHarness` | Console that seeds the database from MockData. |
| `Nullref.CredentialVault.WebsiteApi` | REST API on port 6250. |
| `Nullref.CredentialVault.WebsiteApi.Tests` | Controller integration tests and `ApiSpecTest`. |
| `Nullref.CredentialVault.WebsiteApi.ValidatorTests` | Reflection convention tests (standards section 25). |
| `Nullref.CredentialVault.Website` | React 18 + Vite + TanStack Query, dev server on port 5694. Not in the `.slnx`. |

Dependency order: **Domain.Types <- Infrastructure <- DataStorage <- Integrations.NpiData <- Integrations.Licensing; Services.Core references DataStorage, Infrastructure and all the integrations (NpiData, Licensing, Hirehub, Messaging, Screening, Vms; Messaging, Screening and Vms depend on Infrastructure only); WebsiteApi references Services.Core.** Migrations <- DataStorage. MockData <- DataStorage + Infrastructure. Each `*.Tests` project references what it covers.

## Commands

`global.json` pins the .NET 10 SDK (`10.0.100`, `rollForward: latestFeature`). `Nullref.*` packages come from the public feed `https://nuget.nullref.io/index.json` (see `nuget.config`).

```
dotnet build CredentialVault.slnx
dotnet test  CredentialVault.slnx
```

Ports: API `6250`, website dev server `5694` (searched the reference solution, npi, and HireHub source trees; neither is used).

## Decisions

D1 to D10 are answered in `../docs/sources.md`.

## Deliberate deviations from the standard

- `Nullref.NpiData.ApiClient` is pinned at `2026.1023.1440`, the newest in the feed, rather than copied from the reference solution (which does not use it).
- Docuparse, Geolocation and HtmlSanitizer packages are not referenced; this project has no CV parsing or free-text HTML in phase 1.

## Known gaps / verification status

- **Built and tested on 27 Oct 2026. The owner confirmed `dotnet build`, `dotnet test` and the website checks pass; the same was repeated in a Linux workspace (.NET 10.0.403, Node 22): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed, and `npm run verify` passed. The in-memory provider does not prove Npgsql behaviour; the live e2e suite has not been run.**

