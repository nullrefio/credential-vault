# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.Messaging`: the email and text seams. `IEmailSender` and `ISmsSender` take one envelope and return a `SendResult`; they never throw (standards section 8). Everything that "sends" in the product (reminders, requests, signature links, alerts) goes through `Services.Core/Features/Notification` and `Features/Message`, which call these.

Master rules: [`../AGENTS.md`](../AGENTS.md). Plan: `../../PLAN-EXPANSION.md` section 0.1 (the simulation seam) and part A.

## Layout

- `Services/EmailSender.cs`: `IEmailSender`, `SmtpEmailSender` (real, plain SMTP, decision E1), `SimulatedEmailSender`, and the `[ScopedLifetime]` dispatcher `EmailSender`. `Services/SmsSender.cs`: the same for `ISmsSender` (`TwilioSmsSender`, decision E2).
- `Services/SimulatedDelivery.cs`: the fake provider callback (which recipients bounce, how long delivery takes) and `Redact`.
- `Models/SendModels.cs`: `SendResult`, `SendOutcome`, `EmailEnvelope`, `SmsEnvelope`.
- `ServiceInstallers/MessagingInstaller`: binds `Messaging`, `Simulation`, `Deploy`; throws at start-up when a simulation flag is on and `Deploy:DemoMode` is false.
- Settings POCOs (`MessagingSettings`, `SimulationSettings`, `DeploySettings`, `SimulationGuard`, `PhoneNumber`) live in `Infrastructure`.

## Rules

- **One registration per interface.** The dispatcher is the only `[ScopedLifetime]` class; the real and simulated adapters are `[NoLifetime]` and built by the dispatcher. Do not add a second `[ScopedLifetime]` sender: the last one wins, silently.
- The dispatcher reads `Simulation:Email` / `Simulation:Sms` on every call. One flag per service, never combined.
- A simulated adapter accepts every message and returns a `sim-` id. The delivery result (Delivered, Bounced, Failed) is decided later by the message delivery sweep from the recipient: `@bounce.example` addresses and numbers ending `0000` fail.
- The UI never branches on simulation (plan 0.1.5). Do not add a "simulated" badge.
- Real adapters return `NotConfigured` and log at Warning. Every spot is marked `TODO(sim)`; `grep -r "TODO(sim)"` is the register.

## Tests

`Nullref.CredentialVault.Integrations.Messaging.Tests`: dispatcher choice, `NotConfigured`, segments, the simulated bounce rule and delay.

## Known gaps / verification status

- Built and tested 27 Oct 2026 (see `src/AGENTS.md`).
- `TODO(sim)`: `SmtpEmailSender` (SMTP host, port, user, password, verified sending domain with SPF/DKIM/DMARC) and `TwilioSmsSender` (account SID, auth token, number, A2P 10DLC brand and campaign registration). Neither is built.
