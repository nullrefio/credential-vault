# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.Screening`: the background check and drug screen seam. `IScreeningVendor` takes an order request and returns a `VendorOrder`, and answers a status request with a `VendorStatus`; it never throws. The product orders through `Services.Core/Features/Screening`, which calls this.

Master rules: [`../AGENTS.md`](../AGENTS.md). Plan: `../../PLAN-EXPANSION.md` section 0.1 (the simulation seam) and part G.

## Layout

- `Services/ScreeningVendor.cs`: `IScreeningVendor`, `CheckrScreeningVendor` (real adapter, answers NotConfigured), `SimulatedScreeningVendor`, and the `[ScopedLifetime]` dispatcher `ScreeningVendor`.
- `Models/ScreeningModels.cs`: `ScreeningContact`, `ScreeningOrderRequest`, `VendorOrder`, `VendorStatusRequest`, `VendorStatus`. These are vendor-side shapes, not API models: they never implement `IModel` and never cross a controller (standards section 22).

## Rules

- **One registration per interface.** The dispatcher is the only `[ScopedLifetime]` class; the real and simulated adapters are built by it. Do not add a second `[ScopedLifetime]` vendor: the last one wins, silently.
- A simulated vendor may only run for a clinician created by MockData (`Clinician.IsDemo`) and with its `Simulation:*` flag on (plan 0.1.6). It must never produce a result for a real person.
- The real adapter returns NotConfigured and logs at Warning. The spot is marked `TODO(sim)`; `grep -r "TODO(sim)"` is the register.

## Tests

Covered through `Nullref.CredentialVault.DataStorage.Services.Core.Tests`; this project has no test project of its own.

## Known gaps / verification status

- Built and tested 27 Oct 2026 (see `src/AGENTS.md`).
- `TODO(sim)`: `CheckrScreeningVendor` needs a Checkr (or Sterling / First Advantage) account, API key, packages per kind and a webhook endpoint; the FCRA disclosure and authorization flow comes from the vendor's invitation. Not built.
