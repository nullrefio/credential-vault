# AGENTS.md

## What this is

`Nullref.CredentialVault.Domain.Types`: Every `...Constants` enum and `DatabaseConstantValues`. No dependencies.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- Nine enums plus `PermissionConstants` (with `PermissionCategories`), all `int`-backed with `Unknown = 0`. `CredentialStatusConstants`, `ExclusionOutcomeConstants` and `ReferenceStatusConstants` are additions to the plan's list, needed by the data model in PLAN.md section 3.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
