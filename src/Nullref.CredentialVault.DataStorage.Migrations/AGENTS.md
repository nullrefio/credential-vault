# AGENTS.md

## What this is

`Nullref.CredentialVault.DataStorage.Migrations`: Design-time host, migrations and the runner.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- Runner, design-time factory and `DataMigrationContext` (history table `__ef_migration`) written. Migrations are generated with `dotnet ef migrations add <Name> -p . -s . --context DataMigrationContext` from this folder, then the generated SQL is read (standards section 6); hand-writing a snapshot is forbidden. `InitialCreate` and `AddMessaging` exist; the generated Designer file of `AddMessaging` was removed and its `[DbContext]`/`[Migration]` attributes moved onto the class.
- After `MigrateAsync` the runner applies the C# data migrations in `Manual/` (`IDataMigrationStep`, recorded once each in `data_migration`). Append steps to `DataMigrationRunner.Steps`; never rename an applied one. First step: `SeedMessageTemplates`. Tested in `DataStorage.Migrations.Tests`.
- `appsettings.release.json` has an empty connection string on purpose; the deploy supplies `ConnectionStrings__Default`.
- Local database name: `cv`.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
