# AGENTS.md

## What this is

`Nullref.CredentialVault.DataStorage.Migrations.Tests`: tests for the C# data migrations in `Manual/` and the runner that applies them.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- Uses the EF in-memory provider, so it proves what a step writes and that the runner runs each step once, not Postgres behaviour. The SQL migrations themselves are not run by any test; read the generated SQL when you add one.
