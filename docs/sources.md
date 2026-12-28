# Data sources and decisions (PLAN.md step 1)

Written 2026-10-24 from the NpiData repo (`C:\code\npi`, its `Nullref.NpiData.Website/openapi.json` and
`AGENTS.md` files), the MedicalLicense repo and public Nursys pages. Nothing here was run against a live
NpiData instance.

## 1. NpiData endpoints this project calls

Base path `/api/v1`. The API is open (no auth), per-IP rate limited, and has a separate `bulk` bucket
(default 10 requests per hour per IP). Client: `Nullref.NpiData.ApiClient`, wrapped by `INpiDataGateway`.

| Need | Endpoint | Returns |
|---|---|---|
| Identity at clinician creation | `GET provider/{npi}` | `ProviderModel`: name, credential, active flag, primary taxonomy, `taxonomies[]` (each with license state and number), `stateLicenses[]`, `medicare`, `isExcluded`, `exclusions[]` (OIG LEIE), `samExclusions[]`, `stateMedicaidExclusions[]`, dates |
| Exclusion check | `GET provider/{npi}` (exclusion fields above); `POST provider/verify` `{npi, lastName}` for a quick `{isMatch, isExcluded}` | Per-list entries with `isCurrent`, effective, end and reinstatement dates |
| Many NPIs at once | `POST provider/verify-batch` | CSV, 5,000 rows. **Off unless NpiData `Features:BulkVerify` is true (404 otherwise)** and in the `bulk` bucket. Not relied on. |
| State-board license | `ProviderModel.stateLicenses[]` | `StateLicenseModel`: `licenseStateCode`, `licenseNumber`, `found`, `board`, `licenseType`, `status`, `isCurrent`, `issueDate`, `expirationDate`, `hasPublicDiscipline` (null when unreadable), `disciplineSummary` |
| Monitoring | `GET provider/changes?AfterSequence=&ChangeTypeFilter=&Limit=` and `POST provider/changes/query` (watch list of up to 5,000 NPIs, `afterSequence`, `changeTypeFilter`, `limit`) | `ProviderChangeFeedModel`: `items[]` (`sequence`, `npi`, `changeType`, `detectedTimestamp`, `summary`, `oldValue`, `newValue`), `nextAfterSequence`, `hasMore` |
| Per-NPI history | `GET provider/{npi}/history` | Changes, newest first |
| Data freshness | `GET import-run/sources`, `GET import-run/state-exclusion-coverage` | Last successful load per source; which state Medicaid lists are loaded |

Change types relevant to monitoring: `Deactivated`, `Reactivated`, `ExclusionAdded`, `ExclusionRemoved`,
`MedicareRevoked`, `MedicareOptOutStarted`, `MedicareOptOutEnded`, `LicenseStatusChanged`, `NameChanged`,
`TaxonomyChanged`, `CredentialChanged`, `PendingEnrollmentAdded`, `PendingEnrollmentCleared`.

### Limits on what this project may claim (from NpiData's own "known gaps")

- NPPES: the full 9.55M-row load was **not** run in NpiData's agent VM; only a 300k-row slice was verified.
- State boards: only **TX and CA** are implemented as `StateBoardTx` / `StateBoardCa` in the NpiData importer, with
  header names "guesses from the boards' layouts, unverified". The plan names TX, CA, WA and DE; WA and DE are not
  documented in the NpiData `AGENTS.md` files I read, so **treat only TX and CA as automatic until confirmed**.
- A license number missing from board data means "not in our data", never "invalid".
- State Medicaid exclusion coverage is whatever `state-exclusion-coverage` lists. The plan says five states; the
  gateway must read that endpoint and never assume the list.
- The change feed only reflects loads NpiData has run. If `import-run/sources` shows a source stale, monitoring is
  stale too, and the dashboard must say so.
- NpiData does not expose DEA, life-support certificates or board certifications.

## 2. NPPES license fields

`ProviderModel.taxonomies[]` carries the license state and number NPPES lists per taxonomy slot (used to pre-fill
listed licenses at clinician creation). They are self-reported by the provider and are a hint, not verification.

## 3. Nursys (decision D3, phase 4)

NCSBN offers two institutional products: **e-Notify for Institutions** (real-time licensure and discipline
notifications for nurses you employ) and **Licensure QuickConfirm** (look-up). Both are described as **free for
institutions** on <https://www.ncsbn.org/nursys>. I found no page describing a programmatic API, enrollment
approval criteria or whether a staffing agency qualifies as an "institution". Those need a call to NCSBN and are
**unverified**. Until then nurse licenses use the manual verifier. Source: <https://www.ncsbn.org/nursys>.

### Nurse Licensure Compact member list (decision E10, read 2026-10-27)

Source: <https://www.nursecompact.com/files/NLC_Map.pdf> (linked from nursecompact.com, which says 43 jurisdictions have enacted the compact). The PDF
lists 43 jurisdictions: 40 states with compact licensing implemented, plus Massachusetts, Guam and the U.S. Virgin Islands (enacted, not yet
implemented, no date). Not members per the same page: Alaska, California, Hawaii, Illinois, Michigan, Minnesota, Nevada, New York, Oregon (Washington,
D.C. and the other non-listed states are also not members). The PDF's own footer is dated 2023 but carries 2025 effective dates (Connecticut 1 Oct 2025,
Pennsylvania 7 Jul 2025), so confirm on the compact's site before relying on it. Seeded into `compact_jurisdiction` by the data migration
`20261027-seed-compact-jurisdictions` (`CompactJurisdictionDefaults`); the table, not the code, is the truth afterwards.

## 4. MedicalLicense repo

`C:\code\MedicalLicense\src\Nullref.MedLicense.DataStorage` is a scaffold: `_Base.cs`, `DataContext.cs`,
`GlobalUsings.cs` and an empty `Configuration/_readme.txt`. It has **no entities**, and it uses older base-class names
(`AuditableEntityBase2`) than the standard. **Nothing is reused.**

## 5. Decisions D1 to D10

The plan's recommendations are adopted as written, because none could be checked against anything that argues
otherwise. Change one by editing this table and telling the implementer.

| # | Decision |
|---|---|
| D1 | Single-tenant (`ContextBase`), `Brand` lookup table. |
| D2 | Agency staff (Admin, Credentialer, Recruiter, Viewer) and clinicians sign in; facilities use packet links only. |
| D3 | `ILicenseVerifier` behind a resolver. `NpiDataLicenseVerifier` for states where `stateLicenses[]` is populated (TX, CA confirmed); `ManualLicenseVerifier` elsewhere; Nursys in phase 4 if enrollment works. |
| D4 | Exclusions through NpiData only; no local list copy. No NPI means `ManualReviewNeeded`. |
| D5 | NPDB, FSMB, ABMS, DEA: out of scope; modelled as `VerificationSourceConstants` values. |
| D6 | `IDocumentStore` on local disk under a configured root. |
| D7 | No SSN or date of birth stored. Every packet view logged. |
| D8 | 256-bit opaque token, hash only stored, 30-day expiry, revocable, identical response for wrong, expired or revoked. |
| D9 | API port 6250, website dev server 5694. A search of the reference solution, npi, and HireHub `src` trees found no use of either. |
| D10 | Package pins copied from the reference solution `Directory.Packages.props`. |
