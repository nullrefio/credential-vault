# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.Vms`: `IVmsConnector` sends a Ready assignment's packet to a facility's vendor management system and reads the answer. Master rules: [`../AGENTS.md`](../AGENTS.md).

## Layout

- `Models/VmsModels.cs`: `VmsSubmitRequest`, `VmsResult`, `VmsStatusRequest`, `VmsStatus`.
- `Services/VmsConnector.cs`: `GenericVmsConnector` (real, `[NoLifetime]`, never throws, answers "not connected", `// TODO(sim)`), `SimulatedVmsConnector` (`[NoLifetime]`, demo clinicians only; answers Accepted after 30 s, NeedsInfo for facility code `VMS-LAKE-02`) and one `[ScopedLifetime]` dispatcher on `Simulation:Vms`.

## Rules

- Never throws; every outcome is a value. The real adapter sends nothing until a first vendor is chosen (plan E9).
- Only the demo clinicians reach the simulated connector.
