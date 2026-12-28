# AGENTS.md

## What this is

`Nullref.CredentialVault.WebsiteApi.ValidatorTests`: Reflection convention tests (standards section 25).

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Layout

Adapted from the reference validator tests: `ControllerConventionTests`, `DataConventionTests`, `ModelConventionTests`, `ServiceConventionTests`, sharing `Assemblies`.

Differences from the reference solution, deliberate:

- Access decision: every action must carry `[HasPermission]` or `[HasPermissionSkipValidate]` (not `[Authorize]`/`[AllowAnonymous]`).
- Anonymous actions must be rate limited and be on a reviewed list in `AnonymousActions_AreRateLimited_AndOnTheKnownList`; a new anonymous route fails until it is added there on purpose.
- The `NoReturn` check uses `Contains("NoReturn")`, because our names carry it as a prefix (`CreateNoReturnForgotPassword`).

## Known gaps / verification status

- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
- `scan_models.py` (a regex approximation of the model rules) reported zero issues, but the real tests are stricter and may find more on first run.
