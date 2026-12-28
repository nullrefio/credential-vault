# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.Hirehub.Tests`: xUnit tests for the HireHub integration: the credential roll-up rules, the candidate and supplemental-answer mappers, the kill switch, and the summary queries over an InMemory `DataContext`.

Master rules: [`../AGENTS.md`](../AGENTS.md).

## Known gaps / verification status

- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
- No test exercises the generated HireHub client against a server (the batch request and answer handling in `HirehubClinicianService` is untested). A stub `HttpMessageHandler` test is the next thing to add.
- InMemory does not prove Npgsql behaviour.
