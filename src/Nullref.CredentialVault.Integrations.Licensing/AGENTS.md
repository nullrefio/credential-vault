# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.Licensing`: `ILicenseVerifier` implementations: `ManualLicenseVerifier`, `NpiDataLicenseVerifier` (order 10), `NursysLicenseVerifier` (order 20).

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- `ILicenseVerifier`, `ManualLicenseVerifier`, `LicenseVerifierSelector` (first automated verifier that can try, else manual) written. `NpiDataLicenseVerifier` is step 9; `NursysLicenseVerifier` is phase 4 and depends on NCSBN enrollment (unverified).
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).

## Nursys (Part F1)

- `Nursys/NursysGateway.cs`: `INursysGateway` (`Available`, `QuickConfirm`, `Enroll`, `Unenroll`, `ReadNotifications`), the real `NcsbnNursysGateway` (`[NoLifetime]`, never throws, answers NotConfigured, `// TODO(sim)` for the NCSBN enrollment and API), `SimulatedNursysGateway` (`[NoLifetime]`) and the one `[ScopedLifetime]` dispatcher `NursysGateway`, which uses the simulated adapter only when `Simulation:Nursys` is on **and** the lookup is for a demo clinician (`IsDemo`). A real clinician always reaches the real adapter, so a simulated source never speaks about a real person.
- Simulated answers are decided by the last digits of the license number: `...00` is not found (a typo), `...99` shows an expiry a year before the one recorded (a discrepancy), `...77` is clean at QuickConfirm but e-Notify reports discipline once. Anything else is active and matches the record; the multistate flag comes from `CompactJurisdictionDefaults` (the seed of the `compact_jurisdiction` table, Part F3; the real Nursys answers this itself).
- `NursysLicenseVerifier` handles only nurse licenses (RN, LPN/LVN, APRN by sub-type or profession), never when a person made the check, and only when `Available(isDemo)`. Not found goes to a person, never Failed; discipline or a different expiry is a Discrepancy.
- `ILicenseVerifier.Order` (default 100) sets the order among automated verifiers: state-board data first, then Nursys, then manual.
- Settings: `Nursys:BaseUrl`, `InstitutionCode`, `ApiKey` (`NursysSettings`, Infrastructure).
