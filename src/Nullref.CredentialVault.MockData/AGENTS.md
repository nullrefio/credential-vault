# AGENTS.md

## What this is

`Nullref.CredentialVault.MockData`: Seeded demo clinicians and credentials.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## What it seeds

`MockDataSeeder.Seed(context, purgeData, today, logger)`:

- 5 fictional brands and 5 staff seats, one per role (`admin@`, `credentialer@`, `recruiter@`, `viewer@`, `executive@test.com`; the executive is "Marcus Bell"). Every seeded clinician is `IsDemo`, so the simulated verifiers and vendors answer for them.
- 200 clinicians (`clinician1@` to `clinician200@test.com`), all with the password `test-password-1` (meets `PasswordPolicy`; one hash is reused, because PBKDF2 per row would take minutes).
- About 1,400 credentials across state licenses, board certifications, DEA, life support, exclusion status and supporting documents, with their verification history. Forced buckets: 36 expiring inside 30 days, 40 more inside 90, 14 expired, 70 unverified, 24 pending a manual check, 8 discrepancies, 10 not found in an automated source, 3 rejected. The rest are verified with expiry well ahead. Each credential's status comes from `CredentialStatusRules.Compute`, the same rule the API uses (so this project references `Services.Core`).
- Exclusion checks for every clinician: 3 confirmed on OIG LEIE (with an alert), 5 with no NPI waiting on a manual review.
- Expiry alerts (dedupe keys match `MonitoringSweeps.AlertFor`, so a sweep does not duplicate them), referee requests in every status, and 7 ready-made packets (open, viewed, revoked, expired).
- `MockDataResult.Links` lists openable paths (`/p/{token}`, `/r/{token}`). Tokens come from the seeded generator, so a reseed gives the same links; only their hashes are stored.

- Expansion (`MockDataSeeder.Expansion.cs`, plan K1), drawn from the same generator after the rows above so those are unchanged:
  - 12 facilities in TX, CA, FL, NY and IL (code `VMS-LAKE-02` is "Lakeview Regional", whose system answers NeedsInfo), each with 2 to 4 requirement sets, and about 155 assignments (completed, active, upcoming, a few cancelled). Clinicians are drawn from those licensed in the facility's state, or compact RNs. Gaps and readiness come from `AssignmentRules.Evaluate`/`Readiness` (the API's rule), with a readiness history. Bill rates $180-260 (physicians) and $55-140.
  - 26 weekly `metric_snapshot` readings per metric for the agency and each brand, easing toward better figures (invented). The latest is a week old, so the live sweep can still write today's.
  - 150 or so clinicians with messages (two bounces; text only to those who opted in), health records (TB, MMR), 32 screening orders each with a signed FCRA disclosure (one background check is Consider and raises `ScreeningAdverse`; nothing is rejected), 40 checklists in every status, one in three RNs with a compact license, 12 VMS submissions, two weeks of integration events (some failed), one demonstration partner key.
  - Clinicians are backdated (`CreatedTimestamp` has no public setter, so it is applied through the change tracker after the first save) with a first-cleared date, and every credential has a Created revision.

Everything is fictional. NPIs start with 9 (real ones start with 1 or 2) and carry a valid check digit. Dates are offsets from `today`.

## Known gaps / verification status

- Row ids are random (entity key setters are internal), so only emails, NPIs and link tokens are stable across reseeds.
- `MockDataSeeder.ExpiryAlertKey` duplicates the sweep's key format; `MockDataSeederTests` pins the two together.
- Document extractions are not seeded: they hang off a `CredentialDocument` and no files exist on disk. Deviation from the plan.
- Library requirement sets and checklist templates come from the data migrations, not this seeder; checklists are skipped when no template exists.
- No `CredentialDocument` rows are seeded (there are no files on disk to point at), so evidence downloads have nothing to show in the demo.
- Reference requests are not linked to a credential.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider). Counts in the AGENTS text are from reading the code, not from a run.
