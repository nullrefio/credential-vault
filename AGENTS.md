# AGENTS.md

## What this is

**Nullref.CredentialVault**: verifies and monitors clinician licenses, certifications and sanctions, and produces a reusable credential packet. Proof of concept; not a live service.

## Start here

Read order when arriving cold: `C:\code\standards.md`, then
the reference solution's `AGENTS.md` (the reference layout this repo copies), then
[`PLAN.md`](PLAN.md). If the plan and the standard disagree, **stop and ask**. Don't improvise.

## Layout

```
PLAN.md          The step-by-step implementation plan.
docs/            sources.md: NpiData endpoints, Nursys notes, decisions D1 to D10 (plan step 1).
src/             Everything that builds (.NET solution + the Website npm project). See src/AGENTS.md.
deploy-private/ Local deploy scripts and server details (gitignored, not in the repository).
documentation/   Feature tour + tech-docs (empty until the documentation step).
```

## Status of PLAN.md

| Step | State |
|---|---|
| 1 Verify before writing code | done (`docs/sources.md`; Nursys API access and WA/DE board coverage **unverified**) |
| 2 Solution skeleton | done (built 27 Oct 2026); per-project AGENTS.md written |
| 3 Domain.Types | done (built 27 Oct 2026) |
| 4 to 15 | done, built and unit tested 27 Oct 2026 (steps 4-8: storage, migrations project without `InitialCreate`, infrastructure, NpiData gateway, services; step 9: exclusion checks and `NpiDataLicenseVerifier`; step 10: alerts and monitoring sweeps; step 11: references; step 12: packets; step 13: REST API; step 14: tests; step 15: mock data) |
| 16 | website written; typecheck, lint, 25 unit tests and build pass in Node; the generated client now backs `types.ts`; never run against the real API (see its AGENTS.md) |
| 17 | Website polished; mocked Playwright e2e passes (11 tests, real Chromium); live e2e against API + seeded DB written, never run |
| 18 | HireHub candidate push + credential roll-up built; ApiClient scaffold only (see Integrations.Hirehub/AGENTS.md for the contract mismatch) |
| 19 | `documentation/` (feature tour without screenshots, `tech-docs/`) and `deploy/` (copied from the reference setup) written; deploy never run, placeholders for host and key |

## Added after the plan (built and tested 27 Oct 2026)

Forwarded headers (`UseForwardedHeaders`, trusted networks configurable); `clinicianId` on `auth/me`; optional packet evidence download (per packet, logged per file); admin-only staff seats (API, screen, one-time setup links); the partner endpoint `GET standing/npi/{npi}` with an `X-Api-Key` for the job board badge; a fix so the website's password reset sends the email the API requires; `docs/hirehub-credential-standing-proposal.md` (a proposal for HireHub, awaiting its owner). Each is described in the AGENTS.md of the project it touches. The website parts are covered by the mocked browser tests; the .NET parts have tests written but never run.

## Known gaps / verification status

Built and tested on 27 Oct 2026. The owner confirmed `dotnet build`, `dotnet test` and the website checks pass; the same was repeated in a Linux workspace (.NET 10.0.403, Node 22): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed, and `npm run verify` passed. The in-memory provider does not prove Npgsql behaviour; the live e2e suite has not been run. See `src/AGENTS.md`.

## Local database settings

`appsettings.development.json` is gitignored (it holds machine-local values), so a fresh checkout has none. The API (`WebsiteApi`), `DataStorage.Migrations` and `MockData.TestHarness` each ship an `appsettings.development.example.json`; copy it to `appsettings.development.json` (`appsettings.Development.json` for the API) and edit `ConnectionStrings:Default`. The defaults point at a local PostgreSQL database `credentialvault` (user `postgres`). Run the migrations first, then the harness. `ConnectionStrings__Default` in the environment overrides the file.
