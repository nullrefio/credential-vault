# AGENTS.md

## What this is

`Nullref.CredentialVault.MockData.TestHarness`: Console that seeds the database from MockData.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Usage

`dotnet run --project src/Nullref.CredentialVault.MockData.TestHarness` against a database whose schema already exists. It **purges** by default (`MockData:PurgeData`), always targets PostgreSQL, and exits 1 without a connection string (2 if the database has data and the purge is off). It prints the staff logins and the demo packet and referee paths.

Config: `appsettings.json`, `appsettings.development.json` (local `credentialvault` database, empty password; fill it in locally and do not commit it), then the command line and environment variables (`ConnectionStrings__Default`).

## Known gaps / verification status

- No `appsettings.release.json` is provided; deployment supplies the connection string through the environment.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
