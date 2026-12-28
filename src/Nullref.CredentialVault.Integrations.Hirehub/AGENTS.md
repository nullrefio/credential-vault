# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.Hirehub`: pushes Credential Vault clinicians to HireHub as candidates and builds the credential roll-up HireHub can show. Modelled on the reference solution, but much smaller (no worker, no stored token, no admin screen). Uses the generated `Nullref.HireHub.IntegrationApi.ApiClient` (pinned in `Directory.Packages.props`).

Master rules: [`../AGENTS.md`](../AGENTS.md). Spec of the other side: `C:\code\HireHub\INTEGRATION-API-SPEC.md`.

## Layout

- `Models/`: `HirehubPushResult`, `HirehubSyncResult`, `CredentialStanding` + `CredentialSummary`.
- `Services/`: `HirehubClinicianService` (`Push`, `Sync`), `CredentialSummaryService` (reads the vault only; works with the integration off), `HirehubClientFactory`, `HirehubServiceBase` (kill switch, error-to-result).
- `Utilities/`: `CredentialRollup` (pure rule), `ClinicianExtensions` (candidate mapper, supplemental answers), `HirehubExternalId`, `HirehubText`.
- `ServiceInstallers/HirehubInstaller`: `AddHirehubIntegration`, called from `WebsiteApi/Startup`. `HirehubSettings` lives in `Infrastructure`.

## Rules

- The services never throw at the caller; every outcome is a `HirehubPushResult`. Match on `Code`, never the message.
- **Off by default.** `Hirehub:Enabled=false` and an empty `ApiToken` in every committed file; supply the token through the environment. Until `IsConfigured`, nothing is sent and the database is not touched for pushes.
- Standing: any expired/flagged/rejected credential, or a listed exclusion (latest check per list), is `Blocked`; else any unchecked or no credentials is `Incomplete`; else any expiring is `Expiring`; else `Verified`.
- Only the standing and counts leave the vault: no license numbers, issuers, documents or exclusion detail.

## Deviation from the plan (read this)

The plan says "push credential status to the HireHub candidate". **HireHub's candidate takes only name, email and phone, and its Integration API "never touches tags, notes ..."** (spec 6.4). The only place free-form facts can travel is `supplementalAnswers` on an **application**, and applications are created by the job board, not here. So this project pushes the candidate and provides `CredentialSummary.ToHirehubSupplementalAnswers()` for whoever creates the application to attach. Closing the loop needs a HireHub change. The chosen direction is a candidate credential-standing attribute: the proposal, written in the HireHub spec's own conventions with open questions for its owner, is `docs/hirehub-credential-standing-proposal.md`. Nothing in HireHub was changed, so until it is agreed and built, `Sync` still pushes only the candidate. the job board can also read the same roll-up itself through the partner endpoint `GET standing/npi/{npi}` on the Credential Vault API.

## Known gaps / verification status

- Built and tested 27 Oct 2026 (see `src/AGENTS.md`). The batch request/answer handling mirrors the reference solution but is untested against a server.
- No hook fires a push on clinician create/update, and there is no scheduled sync or admin screen: `IHirehubClinicianService.Sync` must be called by something. No retry or 429 pacing (a 429 is treated as fatal).
- Token is plain configuration, not encrypted storage.
