# AGENTS.md

## What this is

Tests for `Nullref.CredentialVault.Integrations.Messaging`: which adapter the dispatchers pick, that the real adapters return `NotConfigured` instead of throwing, SMS segments, and the simulated bounce/delay rules.

Master rules: [`../AGENTS.md`](../AGENTS.md).

## Known gaps / verification status

- Built and tested 27 Oct 2026 (see `src/AGENTS.md`). No test reaches a real provider.
- `StartupGuardTests`: `AddMessagingIntegration` throws, naming the flag, for each `Simulation:*` flag on while `Deploy:DemoMode` is false (and with no settings at all); it starts in demo mode.
