# AGENTS.md

## What this is

`Nullref.CredentialVault.DataStorage`: Entities, configurations, `DataContext`, `SCHEMA.md`.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- 14 entities, 10 configurations and `DataContext` written from PLAN.md section 3 plus `password_reset_token`. `SCHEMA.md` lists them.
- Not yet checked against `ContextBase`'s guards: every string has `MaxLength`, value types `[Required]`, indexes via `[Indexed]`; the first `DataContext` build will say.
- Soft delete (`DeletedAt`) exists on `clinician` and `credential` but no global query filter is applied; services must filter explicitly.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).

## Nursys enrollment (Part F2)

`nursys_enrollment`: one row per nurse license watched through Nursys e-Notify (`Requested` -> `Enrolled` -> `Withdrawn`). Written by `VerificationService.Persist` and the Nursys sweep; not a derived cache.
