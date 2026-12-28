# Nullref.CredentialVault: implementation plan

Credential Vault verifies and monitors everything a facility needs before a clinician can work:
state licenses, board certifications, DEA registrations, life-support certificates, federal
exclusion-list status, references and supporting documents. It re-checks them on a schedule,
alerts before anything lapses, and produces a credential packet that a facility can open from a
private link. It is a proof of concept, not a live service.

Read order for whoever implements this: `C:\code\standards.md`, then
the reference solution's `AGENTS.md` (the reference layout), then this file. If this plan and the
standard disagree, **stop and ask**. Don't improvise.

---

## 0. What exists today (reuse, don't rebuild)

| Where | What it gives this project |
|---|---|
| `C:\code\npi` (NpiData) | Open REST API + `Nullref.NpiData.ApiClient` package. Already imports and serves: NPPES identity and taxonomies; **OIG LEIE, SAM.gov and five state Medicaid exclusion lists** with verify and bulk-check endpoints; **state board license data for TX, CA, WA and DE**; Medicare revalidation due dates; and an append-only **change feed** (`GET provider/changes`, cursor-based) that emits exclusion, revocation and enrollment events. This project consumes all of that and imports none of it again. |
| `C:\code\MedicalLicense` | An early `Nullref.MedLicense.DataStorage` project. Step 1 checks whether any of its entities are worth reusing. |
| `C:\code\Docuparse`, `C:\code\ResumeParser` | CV parsing, if clinicians upload a CV to pre-fill credentials (phase 5, optional). |

---

## 1. Decisions to confirm before step 2

| # | Decision | Recommendation |
|---|---|---|
| D1 | Tenancy | **Single-tenant** (`ContextBase`, standards §7 skipped), like the reference solution. A `Brand` lookup tags which agency brand a clinician came through. Move to schema-per-tenant (the HireHub pattern) only if this will be sold to other agencies. |
| D2 | Who signs in | Agency staff (roles: Admin, Credentialer, Recruiter, Viewer) and clinicians. Facilities do **not** get accounts; they open a packet through a private link. |
| D3 | License verification source | Every source sits behind an `ILicenseVerifier` interface. **NpiData state-board data** (TX, CA, WA, DE today) verifies automatically where it has the state. Everywhere else: **manual verification with evidence** (the credentialer looks the license up on the board site, uploads a screenshot or PDF, and records the result). Phase 4 adds **Nursys** for nurse licenses if enrollment is possible. Each state NpiData adds later becomes automatic with no change here. |
| D4 | Exclusion sources | **Through NpiData only** (OIG LEIE, SAM.gov, state Medicaid lists). No local copy of any list. NpiData matches by NPI; clinicians without an NPI get a manual check. Monitoring reads NpiData's change feed instead of re-checking everyone. |
| D5 | Paid sources (NPDB, FSMB, ABMS, DEA via NTIS) | **Out of scope** for the proof of concept. Model them as `VerificationSourceConstants` values so they can be added without schema change. |
| D6 | Document storage | Local disk under a configured root for the POC, behind `IDocumentStore`. Never store files in PostgreSQL. S3 is a later swap. |
| D7 | Sensitive data | Never store SSNs or dates of birth (exclusion matching is by NPI, through NpiData). Every packet view is logged. |
| D8 | Packet links | Opaque 256-bit token, **hash stored only** (§21), expires after 30 days, revocable, same response for wrong, expired or revoked. |
| D9 | Ports | API `6250`, website dev server `5694` (the reference solution uses 6240/5684). Confirm they are free. |
| D10 | Package pins | Same as the reference solution (`Nullref.*` 2026.922.700, MediatR 11.x). Upgrade on purpose later. |

---

## 2. Target solution layout

Folders already exist under `src/`. Dependencies flow left to right only (standards §1).

| Project | Holds |
|---|---|
| `Nullref.CredentialVault.Domain.Types` | `CredentialTypeConstants`, `VerificationStatusConstants`, `VerificationSourceConstants`, `AlertTypeConstants`, `StaffRoleConstants`, `PermissionConstants`, `DatabaseConstantValues` |
| `…Infrastructure` (+ `.Tests`) | Settings POCOs, `PasswordHasher`, `SecureToken`, JWT helpers, `StandardConfig`, `IDocumentStore` + disk implementation |
| `…DataStorage` | Entities, configurations, `DataContext` |
| `…DataStorage.Migrations` | `DataMigrationContext`, design-time factory, migrations, runner |
| `…Integrations.NpiData` | Wraps `Nullref.NpiData.ApiClient` behind `INpiDataGateway` (never throws; null implementation for tests): identity lookup, exclusion verify, state-board license lookup, change-feed reader |
| `…Integrations.Licensing` | `ILicenseVerifier` implementations: `ManualLicenseVerifier`, later `NursysLicenseVerifier` |
| `…Integrations.Hirehub` | Pushes credential status to HireHub candidates (phase 4) |
| `…DataStorage.Services.Core` (+ `.Tests`) | Feature slices, `ServiceBase`, `RecurringJobs/` |
| `…MockData` / `…MockData.TestHarness` | Seeded demo clinicians with a realistic mix of verified, expiring and flagged credentials |
| `…WebsiteApi` (+ `.Tests`, `.ValidatorTests`) | REST API, integration tests, convention tests |
| `…Website` | React 18 + Vite + TanStack Query, generated client |

---

## 3. Data model (first cut)

| Table | Purpose |
|---|---|
| `staff_user` | Agency staff seat with `StaffRoleConstants` role |
| `clinician` | NPI, name, profession, email, phone, brand, optional login |
| `credential` | One row per item: type, issuing state or body, number, issue and expiry dates, current status |
| `credential_document` | File metadata (stored by `IDocumentStore`), uploaded by, linked to a credential |
| `verification` | One row per check: credential, source, result, checked at, checked by (null when automated), evidence document, raw-response hash |
| `exclusion_check` | Each clinician × list check (as returned by NpiData) and its outcome (`Clear`, `Listed`, `ManualReviewNeeded`) |
| `npi_feed_cursor` | The last NpiData change-feed position read, so monitoring resumes where it stopped |
| `reference_request` | Referee name, email, token hash, status, responses (jsonb via `PropertyJson`) |
| `alert` | Expiring, expired, discrepancy or exclusion hit; who it went to, acknowledged by |
| `packet` / `packet_item` / `packet_access` | A shareable bundle, the credentials in it, and every view of it |
| `brand` | Lookup: the agency brands a clinician can come through |

`credential.status` is derived from the latest `verification` plus expiry, and is recomputed in one
service method so it can never disagree with its history.

---

## 4. Phase 1: foundation

### Step 1: Verify before writing code
- Read `C:\code\npi\src\AGENTS.md` and its RestApi `AGENTS.md`; record in `docs/sources.md` exactly which NpiData endpoints this project calls (identity, exclusion verify, state licenses, change feed) and what each returns. Note which NpiData sources are "not verified on real files" there, since that limits what this project can claim.
- Record Nursys access requirements and cost (for D3, phase 4).
- Look through `C:\code\MedicalLicense` and record what, if anything, is reused.
- Confirm which NPPES fields NpiData exposes for license numbers.
- **Done when** `docs/sources.md` exists and D1–D10 are answered.

### Step 2: Solution skeleton
- Work through standards §28 "New platform": `.slnx`, `Directory.Packages.props` copied from the reference solution, a csproj in each folder, `GlobalUsings.cs`, `InternalsVisibleTo`, `Nullable`/`ImplicitUsings`.
- Write `src/AGENTS.md` and one `AGENTS.md` + `CLAUDE.md` pointer per project.
- **Done when** `dotnet build` passes on an empty solution.

### Step 3: Domain.Types
- All enums from §2, `PermissionConstants` with categories (§21).

### Step 4: Entities, configurations, context
- Every table in §3, following the "New entity" checklist (§28): `MaxLengthValues`, `[Indexed]`, no `HasIndex`/`HasData`.
- Write `SCHEMA.md` in DataStorage.

### Step 5: Migrations
- `DataMigrationContext`, design-time factory, `__ef_migration` history table, `InitialCreate`, runner `Program`. Apply to a local PostgreSQL database `cv`.

### Step 6: Service foundation and auth
- `ServiceBase`, `IServiceConfiguration`, `ServiceConfiguration`, user context, `IDateService`.
- Staff and clinician login (local JWT, PBKDF2), password reset that never reveals whether an account exists.

---

## 5. Phase 2: the vault

### Step 7: Clinician and credential slices
- `Features/Clinician`, `Features/Credential`, `Features/CredentialDocument`: create, update, list with search, sort and paging.
- Creating a clinician by NPI pre-fills name, profession and listed licenses from the NpiData API (best-effort; never throws).
- Clinicians see and upload their own items; staff see all.

### Step 8: Verification workflow
- `Features/Verification`: a credentialer queue of items needing verification, ordered by expiry and placement date.
- `ManualLicenseVerifier`: records result, evidence document and who verified.
- `RecomputeCredentialStatus` is the only place status changes.

### Step 9: Exclusion checks and automatic license checks
- `INpiDataGateway.VerifyExclusions(npi)` on clinician creation and on demand; store each list's result in `exclusion_check`.
- A clinician with no NPI gets `ManualReviewNeeded`; a person checks and records evidence. Nothing ever auto-confirms a name-only match.
- `NpiDataLicenseVerifier : ILicenseVerifier` for states NpiData covers; the manual verifier for the rest.

### Step 10: Monitoring and alerts
- `RecurringJobs/ExpiryAlertJob` (daily): alerts at 90, 60, 30 and 7 days before expiry.
- `RecurringJobs/NpiChangeFeedJob` (hourly): reads NpiData's change feed from `npi_feed_cursor`, and for any event about one of our clinicians' NPIs (exclusion added, revocation, license change) re-runs that clinician's checks and raises an alert.
- `Features/Alert`: list, acknowledge. Notifications go through an `INotificationService` seam (log-only in the POC).
- Kill switch `Monitoring:Enabled` (§20).

### Step 11: References
- `reference_request` with an emailed private link to a short form; responses stored as jsonb; staff mark the reference verified.

### Step 12: Packets
- Build a packet from selected verified credentials; generate a token; share by link; revoke.
- Public `GET packet/{token}` is anonymous, rate-limited, logs every view, and returns only what was put in the packet.

---

## 6. Phase 3: API, tests and data

### Step 13: REST API
- Controllers derive `AppControllerBase` and only `_mediator.Send(...)`; `[SwaggerOperation]`, permission attributes, `DefaultApiResponses`, exception mapping, security headers, rate limiter.
- `ApiSpecTest` keeps `Website/openapi.json` current.

### Step 14: Tests
- Service tests per slice (`Method_Scenario_Expected`), with a fake `INpiDataGateway`, including: a clinician without an NPI goes to manual review; the feed job resumes from its cursor; status recompute after expiry; a revoked packet link returns the same response as a wrong one.
- `*ControllerIT` per controller with a 401 test; `ValidatorTests` per §25.

### Step 15: Mock data
- About 200 clinicians across five brands, about 1,500 credentials, a few dozen expiring within 30 days, three exclusion hits and five manual reviews (fictional names and NPIs), ready-made packets. Seeded RNG, dates relative to today.

---

## 7. Phase 4: website and integration

### Step 16: Website
- Scaffold like the reference solution's website: generated client, `lib/queries.ts`, lazy routes, design tokens, `StatusBadge`, `verify` script.
- Staff: dashboard (expiring, needs verification, exclusion hits), clinician list, clinician credential grid, verification queue, packet builder.
- Clinician: "what's missing" checklist, upload, alerts.
- Public: packet view at `/p/{token}`.
- Every page footer states that this is a proof of concept.

### Step 17: Website tests
- Vitest units; Playwright e2e for login, verify a license, build and open a packet.

### Step 18: HireHub and the job board hooks
- `Integrations.Hirehub`: push credential status (verified / expiring / blocked) to the HireHub candidate.
- Publish an `ApiClient` package (the NpiData pattern) so the job board can show a "Verified by Credential Vault" badge.

### Step 19: Documentation and deploy
- `documentation/index.html` feature tour (no stack details) and `documentation/tech-docs/`.
- `deploy/` copying the reference Lightsail setup.

---

## 8. Definition of done
- `dotnet build` and `dotnet test` pass on Windows; migrations applied to PostgreSQL; database seeded.
- `npm run verify` passes; Playwright e2e passes against the live API.
- Every project has an `AGENTS.md` with an honest "Known gaps / verification status".
- Every manual-only source is listed as a known gap, with the automated source that would replace it.
