# Proposal for HireHub: a candidate credential-standing attribute

Status: **proposal, not built, nothing agreed.** Written from the Credential Vault side. It is addressed to the HireHub Integration API (`C:\code\HireHub\INTEGRATION-API-SPEC.md`) and written in that spec's own conventions so it can be lifted into it. Nothing in `C:\code\HireHub` was changed.

## Why

Credential Vault wants recruiters in HireHub to see, next to a candidate, whether the person can be placed: licences verified and current, something expiring, something blocked. Today it cannot say so.

- A candidate takes only `firstName`, `lastName`, `email`, `phone` (spec 6.4), and the API "never touches tags, notes, referral or identity verification".
- The one free-form channel is `supplementalAnswers` on an **application** (6.5). Applications are created by the job board (the job board), not by Credential Vault, so Credential Vault cannot attach anything, and a candidate who has not applied has nowhere to carry it.
- Spec section 9, Phase 2 item 2 already names the gap ("Credentials ... `POST /candidates/credentials:batch`").

This proposal is a deliberately **smaller first slice** of that item.

## What is proposed

One new batch route, `POST /candidates/standing:batch`, with up to 250 items, written like every other route (6.0): always 200, one result per item in order, `Created` / `Updated` / `Ignored` / `Failed`, items independent, replay-safe.

```json
{
  "items": [
    {
      "externalId": "cv-3f2c...",             // the candidate's externalId, as pushed through /candidates:batch
      "standing": "Expiring",                  // Incomplete | Verified | Expiring | Blocked
      "total": 4, "verified": 3, "expiring": 1, "blocked": 0, "unverified": 0,
      "asOf": "2026-10-25T09:00:00Z",          // when the vault computed it; required
      "sourceUpdatedAt": "2026-10-25T09:00:00Z"
    }
  ]
}
```

Result item: `{ externalId, status, candidateId, standing, asOf, error }`. A `GET /candidates/{externalId}` gains the same `credentialStanding` object (null until one is pushed).

### What it deliberately does not carry

One word and five counts. No licence numbers, issuers, states, expiry dates, document names, files, or exclusion-list detail. The vault already works this way for every outside reader (`CredentialSummary`; the partner endpoint `GET standing/npi/{npi}`), so HireHub never holds more than the vault would hand any partner. Credentials proper (the Phase 2 `CandidateCredential`) can follow later without changing this.

### Rules, matching the existing candidate rules

- **Client scoped.** The standing is stored on this client's own `ExternalReference` view, like `clientProfile`, not on the shared Candidate row. Another client never sees it, and a recruiter sees the standing of every client that pushed one, labelled with the client.
- **Unknown or another client's candidate:** per-item `candidate_not_found` (404). Nothing is created: a standing cannot make a candidate.
- **Stale writes:** a `sourceUpdatedAt` older than the stored one is `Ignored` with the stored value back and `applied: false` (same as 6.4).
- **Validation:** `standing` must be one of the four names, counts are non-negative and `verified + expiring + blocked + unverified` must equal `total`; otherwise `validation_failed` (422, item).
- **`duplicate_in_batch`** (422, item) as everywhere.
- **Audit:** an `ExternalReference` `Update` only when the standing actually changed. An identical replay writes nothing (the audit log is a serialised hash chain, as 46d notes), so Credential Vault may push its whole list every night.
- **Retention:** removed with the `ExternalReference` on `candidates:unlink`.
- **Never exposed:** unchanged from section 1. This is not demographic data and not recruiter-internal.

### What HireHub shows (suggested; HireHub's call)

- A small badge on the candidate profile and on the ticket card (`Verified`, `Expiring`, `Blocked`, `Incomplete`), with "as of" and the pushing client's name on hover. Status is never colour alone.
- A list filter "Credentials: blocked or expiring".
- Optionally an automation trigger when the standing becomes `Blocked`. Not required for the first slice.

## Alternative if a new route is unwelcome

Allow `supplementalAnswers`-style key/values on the **candidate** batch item, restricted to a small allow-list of keys (`credentialStanding`, `credentialStandingAsOf`). Less structure, no new route, but nothing enforces the counts and HireHub cannot filter on it reliably. Not recommended.

## What it would take on each side

HireHub (a guess, from the 46d/46e shape): one column or JSON field on `ExternalReference`, one service method on the existing candidate service (set-based read and one save, with the same fall-back to item-by-item), one route, result and request models, the profile and ticket badge, tests mirroring the 6.4 ones (client isolation, stale write, replay writes no audit entry, counts must add up, unlink removes it), and a regenerated `Nullref.HireHub.IntegrationApi.ApiClient`.

Credential Vault (after HireHub ships and the client package is regenerated): `HirehubClinicianService.Sync` already builds `CredentialSummary` for every pushed clinician. It would send the same summaries through the new generated method after the candidate batch, in the same kill-switched, never-throws style, and map the `CredentialSummary` fields one to one. That is a small change; the tests would sit beside the existing mapper tests in `Integrations.Hirehub.Tests`.

## Questions for the HireHub owner

1. Is a standing-only first slice acceptable, or should Credential Vault wait for full `CandidateCredential` (Phase 2 item 2)?
2. Client-scoped storage (this proposal) or one shared value per candidate? Shared is simpler but lets one board's vault overwrite another's.
3. Should a `Blocked` standing do anything in HireHub beyond a badge (stop a stage move, raise an SLA alert)? Credential Vault assumes not.
4. Does the standing need an expiry on the HireHub side (hide it if `asOf` is older than N days)? Credential Vault assumes the sync runs at least daily.
