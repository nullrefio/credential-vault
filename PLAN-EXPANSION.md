# Nullref.CredentialVault: expansion plan (business value and new features)

Follows `PLAN.md` (steps 1 to 19, all written; the site is deployed to credentialvault.cc as of 26 Oct 2026). This plan
adds what an agency owner or executive needs to see the value, plus the next features in value order:

| Part | What | From the review of 27 Oct 2026 |
|---|---|---|
| A | Messaging: email and SMS, outbox, templates (shared foundation for everything below) | Needed so reminders, requests and signatures "send" |
| B | Assignments and facility requirement sets | Value section 1 |
| C | Executive dashboard (Insights) | Value section 2 |
| D | ROI calculator (public and in-app) | Value section 3 |
| E | Audit-ready exports | Value section 4 |
| F | Nursys and the Nurse Licensure Compact | Feature 1 |
| G | Health and onboarding records | Feature 2 |
| H | Skills checklists, competency attestations, e-signature | Feature 3 |
| I | Pre-fill from uploaded documents | Feature 4 |
| J | Integrations: HireHub standing, the job board badge, VMS submission | Feature 6 |
| K | Mock data, demo world, marketing site, documentation, demo video | Everything above, on screen |
| L | Tests | Everything above |

Not in this plan (deliberately): the weekly owner digest email, paid sources (NPDB, ABMS, DEA, CAQH), payer enrollment and
multi-tenancy (decision D1 stays single-tenant).

Read order for whoever implements this: `C:\code\standards.md`, the reference solution's `AGENTS.md`, `PLAN.md`, then
this file. If this plan and the standard disagree, **stop and ask**. Don't improvise. Section 0.3 records where this
plan was checked against the standard (27 Oct 2026) and what that changed.

---

## 0. Ground rules for this plan

### 0.1 The product looks complete; the code says honestly what is simulated

The owner's instruction: **the UI, the demos and the marketing text present every feature as working.** Email and SMS
look sent and delivered. Nursys, background-check vendors, VMS and document reading look connected. Where a real
outside service is not wired up yet, the code uses a **simulated adapter** behind the same interface the real one will
implement, and marks the spot with a TODO.

How that is done, everywhere in this plan:

1. **Every outside service sits behind an interface** in the integration project that owns it (`IEmailSender`,
   `ISmsSender`, `INursysGateway`, `IScreeningVendor`, `IDocumentExtractor`, `IVmsConnector`, and the existing
   `IHirehubClient` pattern). Services.Core only ever sees the interface.
2. **Each interface has three classes, in the same file as the interface (standards §1, §8):**
   - the real adapter (`SmtpEmailSender`, ...), which **never throws** (§8 seams): until it is built, or when its
     settings are empty, it returns a `NotConfigured` result and logs at Warning, inside a `// TODO(sim): ...`;
   - a `Simulated...` adapter that behaves like the real service: realistic, deterministic results, a provider id,
     and the same statuses (`Queued -> Sent -> Delivered`, `Ordered -> InProgress -> Complete`,
     `Submitted -> Accepted`), advanced by a sweep on the existing `MonitoringWorker`;
   - one `[ScopedLifetime]` **dispatcher** that implements the interface and picks real or simulated per call from
     its settings flag. The two adapters are `[NoLifetime]` and built by the dispatcher, so there is exactly one
     registration per interface (§8: two `[ScopedLifetime]` implementations means last one wins, silently) and
     nothing is registered by hand (§13).
3. **One flag per service, never combined (§20):** `Simulation:Email`, `Simulation:Sms`, `Simulation:Nursys`,
   `Simulation:Screening`, `Simulation:DocumentReading`, `Simulation:Hirehub`, `Simulation:Vms`. Settings POCO
   `SimulationSettings` in Infrastructure (§20), bound once and registered as a singleton. All default to `true` in
   `appsettings.json` while the site runs in demo mode; `deploy/docker-compose.yml` exposes each as an env var.
4. **Tag every simulated spot `TODO(sim)`** with one line saying what the real version needs (account, key, contract,
   enrollment). `grep -r "TODO(sim)"` is the register; section 6 lists them as of this plan.
5. **The UI never branches on simulation.** It shows what the API returns. There is no "simulated" badge, no
   "coming soon", no greyed-out button. (The owner's call; recorded so nobody "fixes" it.)
6. **Safety guard (non-negotiable):** a simulated **verifier** (Nursys, screening vendor, document extractor) may only
   run when its `Simulation:*` flag is on **and** the clinician was created by MockData (`Clinician.IsDemo = true`, new
   column). For any other clinician the dispatcher uses the real adapter, and if that is not configured the resolver
   falls back to the manual verifier. A simulated adapter must never mark a real person's credential Verified. Startup
   logs a warning naming every simulated adapter that is on, and refuses to start when any `Simulation:*` flag is on
   and `Deploy:DemoMode` is `false` (the setting that records a build made with `VITE_DEMO_MODE=false`).
7. **The proof-of-concept footer stays** (`SiteFooter.tsx`: proof of concept, demonstration data, not a legal
   credentialing determination), as do the title and closing cards in the video. Everything is shown on invented data.
8. `AGENTS.md` files keep their honest "Known gaps / verification status" sections. They are for engineers and list
   every `TODO(sim)`. Public copy does not reference them.

### 0.2 Copy rules for the site and video (replaces principle 4 of `DEMO-VIDEO-PLAN.md` for these features)

- Describe features as working: "Reminders go out by email and text", "Nurse licenses are confirmed through Nursys",
  "Submit straight to the hospital's VMS".
- **No invented customer results.** No "cut onboarding by 40%", no customer counts or logos, no testimonials. The ROI
  calculator (part D) uses the visitor's own numbers; industry figures are quoted with their source.
- No "guarantees compliance" or "Joint Commission approved"/"NCQA certified". Say "audit-ready", "built for Joint
  Commission and facility audits", "flags", "tracks", "logs".
- Partner names (Nursys, NCSBN, Checkr, ShiftWise, etc.) appear only where part F/G/J says so, as "works with" text, no
  logos (we have no permission to use them).

### 0.3 Alignment with `C:\code\standards.md` (checked 27 Oct 2026)

Every part follows the "New entity" and "New feature slice / endpoint" checklists (§28). Points where this plan
touches the standard directly:

| Standard | What it means here |
|---|---|
| §1, §13 projects and DI | Each new project (`Integrations.Messaging`, `.Screening`, `.DocumentReading`, `.Vms`) is named `Nullref.CredentialVault.<Layer>`, has `GlobalUsings.cs`, `InternalsVisibleTo` for its `.Tests`, an `AGENTS.md` + `CLAUDE.md` pointer, and an `.Include<>` in `InstallServicesAllAssemblies` (a missing one is **silently** absent at runtime). |
| §22 vendor wire models | Twilio, Nursys, Checkr and VMS DTOs live in `Integrations.<Vendor>.Models` (or a `Models/<Vendor>Models/` folder in the integration project), never implement `IModel`, never cross a controller, and are mapped in `Utilities/Extensions.cs`. Covered by the POCO exercise test (§25). |
| §8 seams | Vendor interfaces never throw; one `[ScopedLifetime]` per interface (the dispatcher in 0.1). Classic constructors, `IServiceConfiguration` first, no re-injection of what it already carries. |
| §22 background work, Appendix B | This platform uses the `PeriodicTimer` hosted service (`MonitoringWorker`), not Hangfire. Every new loop is a method on `IMonitoringSweeps` (or a sibling sweeps service) with **its own interval key** (`Monitoring:MessageDeliveryIntervalSeconds`, `Monitoring:MetricSnapshotIntervalHours`, `Monitoring:NursysIntervalMinutes`, `Monitoring:ScreeningIntervalSeconds`, `Monitoring:IntegrationPushIntervalMinutes`), gated by `Monitoring:Enabled` and its own feature flag. Where this plan says "job", read "sweep on `MonitoringWorker`". |
| §20 kill switches | One flag per risky feature, never combined: `Messaging:Enabled`, `Messaging:SmsEnabled`, `Integrations:HirehubPushEnabled`, `Integrations:VmsEnabled`, plus the `Simulation:*` flags. Exposed to the UI through `auth/me` (or a settings endpoint) from day one. |
| §3 lookup tables vs enums | Data users may edit without a deploy is a **lookup table**: `health_item_type` (immunization and test sub-types with their validity rules), `compact_jurisdiction`, requirement sets, checklist and attestation templates, message templates. Fixed workflow states stay `...Constants` enums, append-only, `Unknown = 0`. |
| §3 derived values | `assignment.readiness_status`, `assignment.readiness_timestamp` and `assignment_gap` are a **documented denormalised cache**, written in the same `SaveChanges` as the change that caused them (and by the expiry sweep). Recorded in `SCHEMA.md` and DataStorage `AGENTS.md`. `clinician.first_cleared_timestamp` and `assignment.cleared_timestamp` are facts, not derived. |
| §3 append-only | `message` status changes are updates (it is an outbox, not a fact table); `signature`, `report_export`, `verification` and `packet_access` are append-only and never updated or deleted. |
| §6 migrations | Production is live (credentialvault.cc), so migrations are **additive only**; no squash. One migration per part, SQL read before commit, `.Designer.cs` handled per §6. |
| §9, §18 models | Wire dates are NodaTime `LocalDate` / `LocalDateTime`; money is `decimal` (`numeric(18,4)`). Enum type names unique across the platform. Output models `[ReadOnly(true)]`. |
| §12 exports | Every CSV report is a `CsvDataExportService<...>` subclass in `Features/Export/Services/`, fed the **same access-scoped query and filters** as its list endpoint; cells sanitised by the base. PDFs go through one `IPdfRenderer` (decision E3). |
| §15 routes | Singular, lowercase, kebab-case resources: `message`, `message-template`, `contact-preference`, `facility`, `requirement-set`, `assignment`, `insight`, `report`, `screening-order`, `checklist`, `attestation`, `signature`, `integration`, `partner-api-key`. Action names start with a `DefaultApiResponses` prefix (`Get`, `Create`, `Update`, `Delete`, `Execute`, `Queue`); a POST that returns a file is `Create...`. Every action has `[SwaggerOperation]` and a permission attribute. |
| §15, §21 anonymous endpoints | Provider webhooks (`webhook/email`, `webhook/sms`, screening and VMS callbacks) and the public packet PDF are per-action anonymous with `[HasPermissionSkipValidate]`, rate-limited with a named policy, and verify the provider's signature header. |
| §21 permissions | Each new permission is an enum value **plus** a category case in `GetCategoryForPermission`; role seeding stays reflection-driven. Resource checks (a clinician sees only their own checklists, signatures, messages) are in the service. Emailed links (checklist, attestation, screening consent) are 256-bit tokens, hash stored only. |
| §26 frontend | New wire shapes go in `src/lib/types.ts` (the recorded deviation in the Website `AGENTS.md`), hooks in `lib/queries.ts` under the one `queryKeys` factory; every route lazy and permission-guarded; colours only through tokens; `StatusBadge` for every new status. |
| §27 docs, spec workflow | This is a large effort: add `ROADMAP.md` (status of parts A to L, the single status source) and an append-only `PROGRESS.md` at the repo root, and update each touched `AGENTS.md` **in the same change** as the code. `documentation/index.html` stays feature-focused. |

---

## 1. Decisions

E1, E2, E4 and E5 (everything release 1 needs) are confirmed. The rest are confirmed before the part that needs
them starts.

| # | Decision | Recommendation |
|---|---|---|
| E1 | Email provider | **Confirmed 27 Oct 2026: plain SMTP.** Interface `IEmailSender`; real implementation targets **SMTP** first (works with SES, Postmark, SendGrid relay) so no SDK lock-in. A search of the reference solution and HireHub `src` trees found no email sender to reuse (27 Oct 2026). |
| E2 | SMS provider | **Confirmed 27 Oct 2026: Twilio.** `ISmsSender`; real target **Twilio** (Programmable Messaging). Needs A2P 10DLC registration before real US sends; that is the main TODO. |
| E3 | PDF generation | First check the in-house `C:\code\pdf-generator` (a C# object model for creating PDFs) and `C:\code\pdf-render`; prefer one of them if it builds on .NET 10 with a `Nullref.*` package. Otherwise **QuestPDF** (Community licence is free below $1M annual revenue; confirm). Last resort: headless Chromium printing a React print route (heavier image). |
| E4 | Executive seat | **Confirmed 27 Oct 2026.** New role **Executive**: read-only plus Insights, Reports and ROI. Admin also gets them. |
| E5 | Bill rate data | **Confirmed 27 Oct 2026.** Stored per assignment (hourly bill rate, scheduled hours per week). Visible only with `InsightsView`. Pay rates are not stored. |
| E6 | Background checks and drug screens | Store **outcome and dates only** (`Clear`, `Consider`, `Adverse`, plus vendor reference), never the report. Matches D7 (no SSN, no date of birth). The vendor holds the report. |
| E7 | E-signature | Built in (no vendor): typed name + draw-or-type signature, consent text, UTC timestamp, IP, user agent, SHA-256 of the signed content, stored in `signature`. ESIGN/UETA-style click-to-sign. Real; no simulation needed. |
| E8 | Document reading | `IDocumentExtractor`. `C:\code\Nullref.Docuparse` is a **resume/CV** parser (bytes in, `ResumeStandardItem` out, with a licenses bucket): good for text PDFs such as board verification printouts and CVs, not for photos of license cards. Real target: Nullref.Docuparse for text documents plus an OCR step for images (`C:\code\Textract` is a candidate; unverified). Simulated version reads the values MockData stored alongside each demo file. |
| E9 | VMS | One generic `IVmsConnector` with a per-facility setting `VmsKind` (`None`, `Generic`, later named systems). First real target decided by whichever facility asks; until then simulated. |
| E10 | Compact member states | A seeded lookup table `compact_jurisdiction`, **not** hardcoded. The implementer checks the current NLC member list at <https://www.nursecompact.com> on the day and records the date in `docs/sources.md`. |
| E11 | New ports | None. Everything runs in the existing API (6250) and site (5694). |

---

## 1a. Step 0: before part A

- **Build and tests:** the owner confirmed on 27 Oct 2026 that `dotnet build`, `dotnet test` and the website checks
  all pass. Correct the stale "nothing compiled or run" statements in the root `AGENTS.md`, `src/AGENTS.md` and each
  project `AGENTS.md` in place (§27), and say which suites were run and when.
- **Generated client:** `Website/openapi.json` is now the real contract, but the website still uses the
  hand-written `src/lib/types.ts`. Before adding a dozen new resources, run `npm run generate:api`, replace each
  interface in `types.ts` with `Schemas['Name']`, delete the deviation note in the Website `AGENTS.md`, and make
  `check:api` fail on drift. From then on every part regenerates `openapi.json` (ApiSpecTest, Debug) and the client
  in the same commit as its endpoints (§16). The mocked e2e `World` is typed from the same schema so it cannot drift.
- **Spec workflow (§27):** create `ROADMAP.md` (one row per part A to L: state, release, spec link) and an
  append-only `PROGRESS.md`. Each release gets a short spec under `docs/specs/` (locked decisions, scope, steps,
  tests, done-when) taken from this plan before it starts.
- **Patterns to copy from the reference solution:** `Infrastructure/SecretProtector` (AES-GCM) for any vendor secret an Admin
  saves on screen (SMTP password, Twilio token, VMS keys), and the `Integrations.Hirehub` rule "off until an Admin
  saves a token": each integration card in part J stores its settings encrypted in the database and stays on its
  simulated adapter (demo) or off (real) until then.

## 1b. Compliance and data-protection rules (apply in the part named)

| Area | Rule | Part |
|---|---|---|
| SMS consent (TCPA, carrier rules) | Texts only to clinicians with recorded opt-in (`contact_preference.sms_opt_in`, timestamp, source, the exact consent text shown). Every first text says who it is from and "Reply STOP to opt out, HELP for help". STOP/UNSUBSCRIBE/CANCEL set opt-out immediately; HELP returns a fixed reply. Simulated inbound in demo; Twilio inbound webhook real (`TODO(sim)`). | A |
| Email (CAN-SPAM) | Reminder and request emails carry the agency's postal address and a one-click link to email preferences. Password reset and security mail are transactional and always sent. | A |
| Quiet hours and caps | New column `clinician.time_zone` (IANA, default from the state of their primary license). Reminders queue for 09:00 to 19:00 in the clinician's time; at most 2 texts per clinician per day and `Messaging:DailySmsCap` per agency (cost guard). Security messages are exempt. | A |
| Background checks (FCRA) | Ordering requires the clinician's signed disclosure and authorization first (part H signature on a standalone disclosure document), recorded before the vendor order is placed. Adverse or Consider outcomes start a pre-adverse-action checklist for staff; nothing auto-rejects. | G, H |
| Health records | Health and screening items are visible only to Credentialer, Admin and the clinician (new permission `HealthRecordView`; Recruiter and Viewer see "On file" / "Missing" only, never results). Every view of a health item or its document writes a `record_access` row. | G |
| Documents at rest | Files under `IDocumentStore` are encrypted with AES-GCM (per-file key wrapped by a key from settings, `Documents:EncryptionKey`); existing files are encrypted by a one-off C# data migration (§6 `Manual/`). | G |
| Retention | `Retention:MessageBodyDays` (default 365: bodies blanked, metadata kept), signatures and verifications kept for the life of the clinician record plus 7 years (configurable), `record_access` 7 years. A sweep enforces it. | A, G |
| Public claims | Keep an internal "What is live" page in `documentation/tech-docs/operations.html` generated from the `TODO(sim)` register, so sales can answer "is Nursys connected?" truthfully in a conversation. | K |

## 2. Data model additions

All tables follow the "New entity" checklist (standards §28): `AuditableEntityBase`, `MaxLengthValues`, `[Indexed]`,
`EnumConstraint`, soft delete where the existing tables have it. Add each to `SCHEMA.md`. One migration per part
(`AddMessaging`, `AddAssignments`, ...), not one big one.

| Table | Part | Purpose / key columns |
|---|---|---|
| `message` | A | Outbox. `Channel` (Email, Sms), `Kind` (`MessageKindConstants`), `ClinicianId?`, `StaffUserId?`, `ToAddress` (email or E.164 phone), `Subject?`, `Body` (rendered), `TemplateKey`, `Status` (Queued, Sent, Delivered, Failed, Bounced, OptedOut), `ProviderMessageId?`, `QueuedTimestamp`, `SentTimestamp?`, `DeliveredTimestamp?`, `Error?`, `RelatedEntityType?`, `RelatedEntityId?` |
| `message_template` | A | `Key`, `Channel`, `Subject`, `Body` with `{{placeholders}}`, `IsActive`. Seeded; Admin can edit text. |
| `contact_preference` | A | Per clinician: `EmailOptIn`, `SmsOptIn`, `SmsOptInTimestamp`, `SmsOptInSource`. STOP replies set `SmsOptIn=false` (simulated inbound for demo). |
| `facility` | B | Name, city, state, `VmsKind`, `VmsFacilityCode?`, `IsActive`. |
| `requirement_set` | B | Facility (nullable = agency default), name ("ICU RN"), profession, unit, `IsActive`. |
| `requirement_item` | B | Requirement set, `CredentialType`, optional sub-type (e.g. `ACLS`, `TB test`), `MustBeVerified`, `MustBeValidThroughAssignmentEnd`, `AcceptsCompactLicense`, `IsOptional`, `Notes`. |
| `assignment` | B | Clinician, facility, requirement set, unit, `StartDate`, `EndDate`, `Status` (Pending, Submitted, Confirmed, Active, Completed, Cancelled), `BillRateHourly?`, `HoursPerWeek?`, `ClearedTimestamp?`, `ReadinessStatus` (Ready, AtRisk, NotReady, recomputed), `ReadinessTimestamp`. |
| `assignment_gap` | B | Derived rows, recomputed with readiness: requirement item, gap kind (Missing, Unverified, ExpiresBeforeEnd, Expired, Flagged), the credential concerned, the date it lapses. |
| `assignment_readiness_event` | B | Append-only: assignment, from and to readiness, gap summary, `OccurredTimestamp`. Written in the same `SaveChanges` as each readiness change. Feeds "revenue protected" and time-to-ready. |
| `credential_revision` | E | Append-only: every edit to a credential's number, issuer, state, issue and expiry dates, type and sub-type, with who and when. Written in the same `SaveChanges` as the edit (one service method). Without it the "file as of a date" export cannot show what a credential said on that date. |
| `record_access` | G | Append-only: who viewed which health item or document, when, from where. |
| (column) `clinician.time_zone` | A | IANA zone for quiet hours. |
| `metric_snapshot` | C | Daily row per metric key and brand: `SnapshotDate`, `MetricKey`, `BrandId?`, `Value` (decimal). Feeds trend lines. |
| (column) `clinician.first_cleared_timestamp` | C | Set once by recompute when every required item first becomes Verified. Feeds "time to clear". |
| (column) `clinician.is_demo` | 0.1 | True for MockData rows; gates simulated verifiers. |
| `report_export` | E | Who exported what, when, parameters JSON, file hash. Every export is logged (like packet views). |
| (columns) `credential.is_multistate`, `credential.compact_jurisdiction` | F | Multistate RN/LPN license. |
| `health_item_type` | G | Lookup: credential type, sub-type name, validity (months, season end, or none), whether a declination is allowed, `IsActive`. Admin-editable. |
| `compact_jurisdiction` | F | State code, compact (NLC), `IsMember`, `EffectiveDate`, `ImplementationStatus`, `VerifiedOn`. |
| `nursys_enrollment` | F | Clinician, license, `EnrolledTimestamp`, `LastNotificationTimestamp`, `Status`. |
| (columns) `credential.sub_type`, `credential.result`, `credential.result_date` | G | Health items: `SubType` (e.g. `MMR`, `Hep B`, `Varicella`, `Tdap`, `Influenza`, `COVID-19`, `TB (IGRA)`, `TB (skin test)`, `10-panel`, `N95 fit test`), `Result` (`HealthResultConstants`: Positive/Immune, Negative, Clear, Consider, Adverse, Declined with exemption). |
| `screening_order` | G | Background check or drug screen order: clinician, `Kind`, vendor, `VendorReference`, `Status` (Ordered, Invited, InProgress, Complete, Cancelled), `Outcome?`, `OrderedByUserId`, `CompletedTimestamp?`, resulting `CredentialId?`. |
| `checklist_template` | H | Skills checklist: name, profession, specialty, version, `Sections` JSON (`PropertyJson`), each item rated 1 to 4 (No experience ... Proficient) plus frequency. |
| `checklist_assignment` | H | Template version, clinician, `Status` (Sent, InProgress, Submitted, Reviewed), answers JSON, `SubmittedTimestamp`, `ReviewedByUserId?`, resulting `CredentialId` (type `SkillsChecklist`). |
| `attestation_template` | H | Competency or policy attestation (HIPAA, OSHA bloodborne pathogens, fire safety, facility orientation), body text, version, `RequiresSignature`. |
| `signature` | H | Signer (clinician or staff), what was signed (`EntityType`, `EntityId`, version), `TypedName`, `SignatureImage?` (stored via `IDocumentStore`), `ConsentText`, `ContentSha256`, `SignedTimestamp`, `IpAddress`, `UserAgent`. Append-only. |
| `document_extraction` | I | Document, extractor, `Status`, fields JSON (`number`, `issuingState`, `issuingBody`, `issueDate`, `expiryDate`, `holderName`, each with confidence), `AcceptedByUserId?`, `AcceptedTimestamp?`. |
| `integration_event` | J | Outbound push log for HireHub, VMS: target, entity, payload hash, `Status`, `ExternalReference?`, attempts, last error. The queued-worker pattern from `Integrations.Hirehub`. |
| `vms_submission` | J | Assignment, facility, packet, `Status` (Submitted, Accepted, Rejected, NeedsInfo), external id, timestamps. |
| `partner_api_key` | J | The job board `X-Api-Key` moved from config into a table (hashed), so Admin can issue and revoke keys on screen. |

New constants in `Domain.Types` (same `[Display]` / `[Description]` style):
`MessageChannelConstants`, `MessageStatusConstants`, `MessageKindConstants`, `AssignmentStatusConstants`,
`ReadinessStatusConstants`, `GapKindConstants`, `HealthResultConstants`, `ScreeningKindConstants`,
`ScreeningStatusConstants`, `ChecklistStatusConstants`, `ExtractionStatusConstants`, `VmsKindConstants`,
`VmsSubmissionStatusConstants`, `IntegrationStatusConstants`.

Additions to existing constants:

- `CredentialTypeConstants`: `Immunization = 8`, `TbTest = 9`, `DrugScreen = 10`, `BackgroundCheck = 11`,
  `FitTest = 12`, `PhysicalExam = 13`, `SkillsChecklist = 14`, `CompetencyAttestation = 15`, `ContinuingEducation = 16`.
- `VerificationSourceConstants`: change the `Nursys` description to "NCSBN Nursys QuickConfirm and e-Notify"; add
  `ScreeningVendor = 10`, `ClinicianAttestation = 11`, `DocumentExtraction = 12` (pre-fill only, never verifies on its
  own).
- `AlertTypeConstants`: `ExpiresBeforeAssignmentEnd = 10`, `AssignmentNotReady = 11`, `NursysDiscipline = 12`,
  `ScreeningAdverse = 13`, `MessageFailed = 14`.
- `StaffRoleConstants`: `Executive = 5`.
- `PermissionConstants` (new category each): `AssignmentView`, `AssignmentEdit`, `FacilityView`, `FacilityEdit`,
  `InsightsView`, `ReportExport`, `MessageView`, `MessageSend`, `TemplateEdit`, `ScreeningOrder`, `ChecklistView`,
  `ChecklistAssign`, `ChecklistReview`, `IntegrationView`, `IntegrationManage`, `HealthRecordView`
  (Credentialer, Admin; see 1b).

Role mapping (update `PermissionConstants` role table and `lib/permissions.ts`):

| Permission | Viewer | Recruiter | Credentialer | Executive | Admin |
|---|---|---|---|---|---|
| Assignment view / edit | view | both | both | view | both |
| Facility view / edit | view | view | both | view | both |
| Insights view | | | | yes | yes |
| Report export | | | yes | yes | yes |
| Message view / send | view | both | both | view | both |
| Template edit | | | | | yes |
| Screening order | | yes | yes | | yes |
| Checklist view / assign / review | view | view, assign | all | view | all |
| Integration view / manage | | view | view | view | both |

`credential.status` is still set only by `RecomputeCredentialStatus`. **Assignment readiness is set only by a new
`RecomputeAssignmentReadiness`**, called from the same places (after any verification, credential edit, expiry sweep,
assignment edit, requirement-set edit).

---

## 3. Part A: messaging (email and SMS)

Everything else "sends" something, so this comes first.

### Step A1: Integrations.Messaging project
- New project `Nullref.CredentialVault.Integrations.Messaging` (Infrastructure <- it <- Services.Core). Never throws;
  returns a result type, as `Integrations.Hirehub` does.
- `IEmailSender.Send(EmailEnvelope) -> SendResult { Accepted, ProviderMessageId, Error }`; `ISmsSender` likewise
  (E.164 numbers, 160-character segments counted).
- `SmtpEmailSender` (never throws; `NotConfigured` until built): `// TODO(sim): needs SMTP host, port, user, password and a verified sending domain (SPF, DKIM) for credentialvault.cc.`
- `TwilioSmsSender` (never throws; `NotConfigured` until built): `// TODO(sim): needs Twilio account SID, auth token, a number and A2P 10DLC brand + campaign registration.`
- `SimulatedEmailSender` / `SimulatedSmsSender`: accept, return `sim-<guid>` ids, write the full message to the log
  at Information; a delivery-status callback is faked by `MessageDeliverySweep` (A3) 2 to 20 seconds later. Addresses
  ending `@bounce.example` or numbers ending `0000` produce Bounced/Failed so the failure UI is demonstrable.
- `EmailSender` / `SmsSender`: the `[ScopedLifetime]` dispatchers (0.1), choosing by `Simulation:Email` / `Simulation:Sms`.

### Step A2: Features/Message slice
- Replace `LogOnlyNotificationService` with `NotificationService` that renders a `message_template`, writes a
  `message` row (Queued), then hands it to the sender. `SendPasswordReset`, `SendReferenceRequest`, `SendAlert` keep
  their signatures, so callers do not change.
- New sends: `SendRenewalReminder` (clinician, credential; email + SMS if opted in), `SendMissingItemsRequest`
  (clinician, assignment gaps), `SendChecklistRequest`, `SendAttestationRequest`, `SendScreeningInvite`,
  `SendPacketLink` (to a facility contact, optional; the link is still shown once to staff).
- Reminder cadence: the existing expiry sweep also queues clinician reminders at 60, 30, 14 and 7 days, one per
  window (dedupe key as for alerts). Respect `contact_preference`.
- Endpoints: `GET message` (filter by clinician, channel, status, kind; paged), `GET message/{id}` (rendered body),
  `POST message` (`CreateMessage`: staff composes a one-off to a clinician from a template or free text, `MessageSend`),
  `GET/PUT message-template` (Admin), `GET/PUT clinician/{id}/contact-preference`.
- Templates are seeded with plain, friendly copy and the Credential Vault sign-off; links use the configured
  `PublicUrl`.

### Step A3: Delivery sweep
- `IMonitoringSweeps.RunMessageDeliverySweep()` on `MonitoringWorker` (`Monitoring:MessageDeliveryIntervalSeconds`, default 15; behind `Monitoring:Enabled` and `Messaging:Enabled`): sends Queued rows, and for the
  simulated senders advances Sent -> Delivered. Real senders: `// TODO(sim): replace with provider webhooks (SES/Postmark bounce + delivery, Twilio status callback) at POST webhook/email and POST webhook/sms.`
- A Failed or Bounced message raises a `MessageFailed` alert to staff.

### Step A4: Website
- Clinician detail page: new **Messages** tab: a timeline of every email and text to this clinician (channel icon,
  subject or first line, status badge with glyph: Queued, Sent, ✓ Delivered, ✕ Bounced), click for the rendered
  message in a dialog styled as an email or a phone bubble. "Send a reminder" button (template picker, preview, send).
- Every action that sends shows a toast: "Email sent to dana.reyes@… · Text sent to (•••) •••-0142".
- Reference, packet and checklist screens show "Sent 2 min ago · Delivered" next to the request.
- `/staff/messages`: the outbox for all clinicians, filters, counts by status.
- `/staff/settings/templates` (Admin): edit template text with a live preview and a "Send me a test" button.
- Clinician `/me/settings`: email and text preferences, phone number, SMS consent text.

**Done when** a reminder can be sent from the clinician page and appears in the timeline as Delivered, a bounce
raises an alert, and the clinician can turn texts off.

---

## 4. Part B: assignments and facility requirements (value section 1)

### Step B1: Facilities and requirement sets
- `Features/Facility`, `Features/RequirementSet`: CRUD, list with search; requirement items edited inline.
- Seed a library of agency default sets (copy into a facility and adjust): "RN – Med/Surg", "RN – ICU", "RN – ED",
  "RN – L&D", "LPN", "CNA", "Respiratory therapist", "Physical therapist", "Physician – Hospitalist", "CRNA". Each lists
  license, BLS/ACLS/PALS/NRP as appropriate, TB, immunizations, drug screen, background check, skills checklist,
  HIPAA and OSHA attestations, facility orientation.

### Step B2: Assignments
- `Features/Assignment`: create (clinician, facility, requirement set, dates, rates), edit, cancel, list (filters:
  status, facility, readiness, starts within N days).
- `RecomputeAssignmentReadiness(assignmentId)`: for each requirement item find the best matching credential
  (type, sub-type, state; a multistate compact license satisfies a license requirement in another member state when
  `AcceptsCompactLicense`), then classify: met, Missing, Unverified, Expired, Flagged, ExpiresBeforeEnd. Readiness =
  Ready (no gaps), AtRisk (only ExpiresBeforeEnd gaps, or start within 14 days with Unverified items), NotReady.
  Writes `assignment_gap` rows, sets `ClearedTimestamp` the first time it becomes Ready.
- Alerts: `ExpiresBeforeAssignmentEnd` (one per credential per assignment), `AssignmentNotReady` 14 and 3 days
  before start.
- `POST assignment/{id}/request-missing`: one message to the clinician listing exactly what is missing, with an upload
  link (part A).
- `POST assignment/{id}/packet`: builds a packet from the credentials that meet the requirement set (reuses
  `Features/Packet`), ready to send or submit to VMS (part J).

### Step B3: Website
- `/staff/assignments`: table (clinician, facility, unit, dates, readiness badge, gap count), filter chips
  "Not ready", "At risk", "Starting in 14 days".
- Assignment page: header with readiness, a requirement checklist (each row: requirement, matched credential,
  status, lapse date), buttons: Request missing items, Build packet, Submit to VMS.
- `/staff/facilities` and a facility page with its requirement sets and current assignments.
- Clinician detail: **Assignments** tab; credential rows show "Needed for Memorial ICU until 14 Feb".
- Staff dashboard gains a tile "Starting in 14 days, not ready".
- Clinician `/me`: "Your next assignment" card with its own checklist and upload buttons.

**Done when** a requirement set applied to Dana's assignment shows her ACLS gap and the license that expires before
the end date, and fixing them flips the assignment to Ready.

---

## 5. Part C: executive dashboard, "Insights" (value section 2)

### Step C1: Metrics service
`Features/Insights/Services/InsightsService` computes, per brand and overall, for a date range:

| Key | Definition |
|---|---|
| `readiness.rate` | Assignments Active or starting within 30 days that are Ready / all such assignments |
| `clinicians.cleared.rate` | Active clinicians with every credential they hold Verified and current / active clinicians |
| `time_to_clear.median_days` (and p90) | Clinician `CreatedTimestamp` to `FirstClearedTimestamp`, for clinicians cleared in the range |
| `assignment.time_to_ready.median_days` | Assignment created to `ClearedTimestamp` |
| `revenue_at_risk` | Sum over AtRisk/NotReady active or upcoming assignments of `BillRateHourly × HoursPerWeek / 7 × days from lapse (or start) to assignment end` |
| `revenue_protected` | Same formula for assignments that were AtRisk and became Ready before the lapse date, in the range |
| `queue.pending`, `queue.age.median_hours`, `queue.age.p90_hours` | Pending verifications and their age |
| `throughput.per_credentialer` | Verifications recorded per credentialer per week |
| `automation.rate` | Verifications by an automatic source (NpiData, Nursys, screening vendor) / all verifications |
| `packets.sent`, `packets.opened.rate`, `packets.time_to_first_open.median_hours` | From `packet` and `packet_access` |
| `alerts.open`, `alerts.time_to_ack.median_hours` | From `alert` |
| `messages.delivered.rate` | From `message` |
| `exclusion.hits.open` | From `exclusion_check` |

### Step C2: Snapshots and trends
- `IMonitoringSweeps.RunMetricSnapshotSweep()` (`Monitoring:MetricSnapshotIntervalHours`, default 24; runs once per UTC day, idempotent by date) writes one `metric_snapshot` row per key per brand.
- `GET insight/summary?from&to&brandId`, `GET insight/trend?key&weeks=12&brandId`,
  `GET insight/at-risk` (the assignments behind revenue at risk, sorted by amount).

### Step C3: Website `/staff/insights` (Executive, Admin)
- A page in the app, built with the site's tokens (seal blue, ink, status colours only for status). Charts are
  hand-rolled SVG components in `components/charts/` (no chart library), with a text value next to every mark.
- Top row of stat tiles with a 12-week sparkline and the change versus the previous period: Ready to work,
  Median time to clear, Revenue at risk, Revenue protected.
- Second row: Verification queue (count, median age), Automation rate, Packet open rate, Open alerts.
- "Placements at risk" table: clinician, facility, start, what lapses and when, amount at risk; click through to the
  assignment.
- Charts: time to clear by week (line), readiness by brand (bar), queue age (line), where verifications came from
  (bar by source).
- Brand filter and date range; "Export" (part E) and "Open ROI calculator" (part D, pre-filled).
- Executive seat lands on `/staff/insights` after sign-in; add "Executive" to the demo role buttons.

**Done when** the Executive demo login lands on Insights with 26 weeks of trend data and every figure links to the
rows behind it.

---

## 6. Part D: ROI calculator (value section 3)

- Pure front-end calculation in `src/lib/roi.ts` with unit tests; formula shown on the page ("How we calculate this").
- Inputs (sliders with number boxes): placements per year, average bill rate per hour, hours per week, gross margin %,
  current days from offer to cleared, expected days with Credential Vault (visitor sets it; default = current minus 5,
  labelled "your estimate"), credentialers on staff, loaded cost per credentialer, clinicians per credentialer today,
  lapsed-credential incidents per year and cost per incident (optional).
- Outputs: billable revenue recovered per year (`placements × days saved × hours per week / 7 × bill rate`), gross
  margin recovered, credentialer capacity freed (clinicians per credentialer at the automation rate entered),
  incident cost avoided, and a simple payback line if a price is entered.
- Two places:
  - Public `/roi` (linked from the home page "See what faster clearance is worth"): blank defaults, with an
    "Industry context" box quoting sourced figures only (credentialing typically 90 to 180+ days; delays cost
    thousands per provider per day), each with its link. Sources to cite: BlueHive "The true cost of a lost placement",
    Medwave "Hidden costs of inefficient credentialing". Re-check the figures at implementation time.
  - In-app (`/staff/insights/roi`): pre-filled from the agency's own Insights numbers (median time to clear, average
    bill rate, assignments per year, automation rate).
- "Download as PDF" (part E's PDF service) and "Copy summary" for an email.
- Label every output "Estimate based on the numbers you entered". No claimed customer result anywhere.

**Done when** `roi.test.ts` covers the formula and the in-app page opens pre-filled from Insights.

---

## 7. Part E: audit-ready exports (value section 4)

### Step E1: PDF and CSV service
- `Infrastructure/Reports/IPdfRenderer` (decision E3). CSV reports are `CsvDataExportService<...>` subclasses in
  `Features/Export/Services/` (standards §12), each fed its list endpoint's access-scoped query. Shared letterhead: seal, agency
  name, generated-at, generated-by, page x of y, footer with the file's SHA-256 and "Generated by Credential Vault".
- Every export writes a `report_export` row; `GET report-export` lists them (Admin).

### Step E2: Clinician file as of a date
- `GET clinician/{id}/file?asOf=2026-06-01` (JSON) and `/file.pdf`: every credential as it stood on that date,
  rebuilt from the append-only `credential_revision` and `verification` history: status, source, who checked, when,
  evidence file names and hashes, exclusion results, references, checklists and signatures.
- Website: on the clinician page, "Audit file" button with a date picker (defaults to the start date of a chosen
  assignment); preview on screen, download PDF.

### Step E3: Packet PDF with verification certificate
- `GET packet/{token}/pdf` (public, logged as a packet access) and staff `GET packet/{id}/pdf`: the packet contents,
  plus a **verification certificate** page per credential (source, result, checked at, checked by or "automatic",
  evidence hash). Public packet page gets "Download PDF".

### Step E4: Compliance reports
- `GET report/compliance?brandId&facilityId&asOf&format=csv|pdf`: one row per clinician × requirement (assignment
  based) or × credential: status, expiry, last verified, source.
- `GET report/expirations?days=90`, `GET report/exclusion-screening?from&to` (every check run, list, outcome: the
  monthly OIG/SAM screening evidence auditors ask for), `GET report/verification-activity?from&to` (who verified
  what), `GET report/packet-access?from&to`.
- Website `/staff/reports`: report cards with a short description, parameters, "Download CSV", "Download PDF", and
  "Recent exports".
- Copy: "Audit-ready reports for Joint Commission, facility and payer audits". Not "certified" or "approved".

**Done when** each report downloads from the mocked site and the live API, and each export is logged.

---

## 8. Part F: Nursys and the Nurse Licensure Compact (feature 1)

### Step F1: Integrations.Licensing
- `INursysGateway`: `QuickConfirm(licenseNumber, state, lastName) -> NursysLicenseResult` (status, type, expiry,
  multistate flag, discipline flag) and e-Notify `Enroll(nurse)`, `Unenroll`, `ReadNotifications(since)`.
- `NursysGateway`: `// TODO(sim): NCSBN e-Notify for Institutions enrollment (free for institutions per ncsbn.org/nursys); confirm a staffing agency qualifies, get the institution code and API access; see docs/sources.md §3.`
- `SimulatedNursysGateway`: answers from the demo clinician's stored license (Verified, or Discrepancy for a seeded
  mismatch, NotFoundInSource for a seeded typo) and emits a seeded discipline notification once per demo run.
- `NursysLicenseVerifier : ILicenseVerifier` for RN, LPN/LVN, APRN license types in any state. Resolver order:
  NpiData state board (TX, CA, WA, DE) -> Nursys (nurse licenses) -> Manual. Respect the 0.1 safety guard.

### Step F2: Monitoring
- On a nurse license being verified, enroll in e-Notify. `IMonitoringSweeps.RunNursysSweep()` (`Monitoring:NursysIntervalMinutes`, default 60) reads
  notifications and, for status change or discipline, re-verifies and raises `LicenseStatusChanged` or
  `NursysDiscipline`.

### Step F3: Compact
- `compact_jurisdiction` seeded and checked (E10). A multistate license records `IsMultistate` and home state.
- Requirement matching (B2) treats a multistate license from a member home state as meeting a license requirement
  in another member state, and shows "Multistate (compact) license from TX" on the assignment checklist.
- Credential editor: "Multistate license" toggle, only offered for RN/LPN in member states.

### Step F4: Website and copy
- Verify dialog: for a nurse license, "Check Nursys" runs and shows the result with the source. Badge on the
  credential: "✓ Verified · Nursys".
- Home page "How it checks" section adds "Nurse licenses in every state, confirmed through Nursys, and watched for
  discipline" and "Multistate compact licenses recognized".

**Done when** a demo RN license in Florida verifies through the Nursys path and a seeded discipline notice raises an
alert.

---

## 9. Part G: health and onboarding records (feature 2)

### Step G1: Credential types and rules
- New credential types (section 2); sub-types and their rules in the seeded, Admin-editable lookup table
  `health_item_type` (standards §3: user-editable data is a table, not an enum), e.g. TB valid 12 months, flu for the season (expires 31 Mar, configurable), fit test 12 months, physical 12 months,
  drug screen valid 30 days for a start, background check valid 12 months; titers do not expire.
- Declination with exemption (flu, COVID-19) is a valid outcome when the requirement item allows it.
- Evidence document required to verify, exactly like licenses. `RecomputeCredentialStatus` handles `Result`
  (an Adverse or Positive-without-clearance result is Flagged).

### Step G2: Screening orders (background check, drug screen)
- `Integrations.Screening` project: `IScreeningVendor.Order(kind, clinician contact, package) -> VendorOrder`,
  `GetStatus(reference)`.
- `CheckrScreeningVendor` (first real target): `// TODO(sim): needs a Checkr (or Sterling / First Advantage) account, API key, packages per kind, and webhook endpoint; FCRA disclosure and authorization flow comes from the vendor's invitation.`
- `SimulatedScreeningVendor`: Ordered -> Invited (sends the clinician an invite through part A) -> InProgress ->
  Complete with outcome Clear (or Consider for one seeded clinician) over about a minute; creates the credential and a
  verification with source `ScreeningVendor`.
- Stores outcome only (E6). Adverse/Consider raises `ScreeningAdverse` to Credentialer and Admin; it never auto-rejects.
- Endpoints: `POST screening-order` (`CreateScreeningOrder`), `GET screening-order?clinicianId=`,
  `PUT screening-order/{id}/cancel` (`UpdateScreeningOrderCancel`). Status advanced by
  `IMonitoringSweeps.RunScreeningSweep()` (`Monitoring:ScreeningIntervalSeconds`).

### Step G3: Website
- Clinician detail: **Health & screening** tab grouped as Immunizations, TB, Drug screen, Background check, Fit test,
  Physical. Each with status, result, date, expiry, evidence.
- "Order background check" / "Order drug screen" dialog (package, confirm), then a live status timeline.
- Clinician `/me`: health items in the checklist; "Upload your record" with type and sub-type picked from a list.

**Done when** an order placed for Dana moves to Complete · Clear on its own and her assignment gap for it closes.

---

## 10. Part H: skills checklists, attestations, e-signature (feature 3)

### Step H1: Signatures (real, no simulation)
- `Features/Signature`: `Sign(entity, version, typedName, image?)` stores the row in E7; content hash is of the exact
  rendered text + answers. `GET signature/{id}` shows the record; signed PDFs include a signature block
  (name, timestamp, IP, hash).
- Re-signing a new version creates a new row; nothing is updated in place.

### Step H2: Skills checklists
- Seed checklist templates: Med/Surg RN, ICU RN, ED RN, L&D RN, OR RN, Tele RN, PT, RT. Sections and items with a
  1 to 4 proficiency scale and frequency. Templates are versioned; Admin can copy and edit.
- `POST clinician/{id}/checklist` assigns (sends the request through part A); clinician fills it on `/me`, saving as
  they go, then signs and submits. Credentialer reviews (Reviewed creates the `SkillsChecklist` credential, valid 12
  months, Verified with source `ClinicianAttestation`).
- The packet can include the checklist summary (proficiency per section) and the signed PDF.

### Step H3: Competency and policy attestations
- Attestation templates (HIPAA, OSHA bloodborne pathogens, fire and electrical safety, facility orientation, code of
  conduct). Assigned singly or automatically by a requirement set; clinician reads, signs; becomes a
  `CompetencyAttestation` credential, valid per template (usually 12 months).
- Optional short quiz on an attestation (multiple choice, pass mark); score stored on the assignment.

### Step H4: Website
- Clinician `/me/checklists/:id`: one section per page, progress bar, autosave, review screen, sign dialog (typed name,
  draw pad or "use typed signature", consent text), confirmation.
- Staff: **Checklists** tab on the clinician page; `/staff/checklists` for templates and the review queue.

**Done when** Dana completes and signs an ICU checklist, a credentialer reviews it, and it appears in her packet with the
signature block.

---

## 11. Part I: pre-fill from uploaded documents (feature 4)

- `Integrations.DocumentReading`: `IDocumentExtractor.Extract(stream, contentType, hintType?) -> ExtractionResult`
  (fields with confidence, detected type).
- `DocuparseDocumentExtractor` (never throws): `// TODO(sim): Nullref.Docuparse for text PDFs (C:\code\Nullref.Docuparse, a CV parser with a licenses bucket) plus OCR for photos (C:\code\Textract is a candidate); add license, certificate and immunization-record field rules.`
- `SimulatedDocumentExtractor`: returns the values MockData stored next to each demo file (`.fields.json` sidecar in
  the demo document store), and for any other upload in demo mode, values derived from the file name pattern used by
  the demo (`license-TX-RN-123456-2027-08-31.pdf`), with confidence 0.82 to 0.98. Never used for a non-demo clinician
  (0.1 guard): they get an empty result and type the values.
- On upload (`CredentialDocument` create), run extraction in the background; `GET document/{id}/extraction`.
- Website: after upload, a "We read this from your document" panel with the fields pre-filled and a confidence dot
  per field (high, check this), "Looks right" to accept, or edit. Staff and clinician both get it. Accepting fills the
  credential; it is still Unverified until verified (extraction never verifies; `DocumentExtraction` source is
  recorded as how the data was entered).
- Home page copy: "Upload a photo of a license and the details fill themselves in. Staff confirm, never retype."
- Mobile: the upload input accepts the camera (`capture="environment"`) on phones.

**Done when** uploading a demo license fills number, state and expiry, and the user confirms them.

---

## 12. Part J: integrations (feature 6)

### Step J1: HireHub credential standing
- Our side of `docs/hirehub-credential-standing-proposal.md`: `IMonitoringSweeps.RunIntegrationPushSweep()`
  (`Monitoring:IntegrationPushIntervalMinutes`; full list nightly, changed clinicians in between, behind
  `Integrations:HirehubPushEnabled`) sends `POST /candidates/standing:batch` through `integration_event`.
- `// TODO(sim): HireHub has not agreed or built the route (proposal awaiting its owner); until then SimulatedHirehubClient returns Created/Updated per item.`
- Website `/staff/integrations`: a HireHub card (status Connected, last push time, items pushed, last errors),
  "Push now", per-clinician "In HireHub as candidate · Standing: Verified".

### Step J2: the job board badge
- Finish `Nullref.CredentialVault.WebsiteApi.ApiClient` (scaffold today) with `GetStanding(npi)`; publish to the
  local feed like the NpiData client.
- `partner_api_key` table and an Admin screen (issue, name, last used, revoke; key shown once).
- An embeddable badge: `GET standing/npi/{npi}/badge.svg` (key-scoped, cached 15 min) showing "✓ Verified by
  Credential Vault · as of date"; a copy-paste snippet on the integrations page.
- `// TODO(sim): the job board has not added the badge to its profile page; change goes in the job board's own repository.`

### Step J3: VMS submission
- `Integrations.Vms`: `IVmsConnector.Submit(assignment, packet, facilityCode) -> VmsResult`, `GetStatus(id)`.
- `GenericVmsConnector`: `// TODO(sim): no VMS chosen (E9); first real one decided by the first facility that asks. Needs vendor API access per facility/MSP.`
- `SimulatedVmsConnector`: Submitted -> Accepted after about 30 s (NeedsInfo for one seeded facility, with a note).
- Assignment page: "Submit to VMS" (enabled when Ready and the facility has a VMS), then status with history.
- Facility editor: VMS kind and facility code.

**Done when** the integrations page shows HireHub, the job board and VMS as connected with recent activity, and an
assignment can be submitted and accepted.

---

## 13. Part K: data, demo, site, docs, video

### Step K1: MockData (.NET) and backfills
- Mark every seeded clinician `IsDemo = true`. The live demo database already holds seeded rows, so the part A
  migration's C# data migration (§6 `Manual/`) sets `is_demo = true` for every existing clinician whose email matches
  the MockData pattern (`@test.com` and the seeded clinician domain); re-running the harness also sets it.
- Backfill `clinician.first_cleared_timestamp` from the verification history (the latest of each required
  credential's first Verified time) and an initial `credential_revision` row per credential, in the same data
  migrations, so Insights and the audit file are not empty on day one.
- 12 facilities across five states, each with 2 to 4 requirement sets; about 160 assignments (past, active, upcoming),
  bill rates $55 to $140/h for nursing and allied, $180 to $260/h for physicians, so Insights totals look plausible.
- 26 weeks of `metric_snapshot` history with a gentle improving trend in time to clear and readiness (invented data;
  the footer says so).
- Messages for each clinician (reminders, requests) across statuses, including two bounces.
- Health records, screening orders (one Consider), checklists (some Sent, some Submitted, most Reviewed), signatures,
  extractions, integration events, VMS submissions, compact licenses for a third of RNs.
- Seeded RNG, dates relative to today, as now.

### Step K2: Mocked world (website e2e)
- Extend `e2e/mocked/world.ts` and `fixtures.ts` with every new resource, and Dana's story: an ICU assignment at a
  fictional "Lakeview Regional" starting in 19 days with two gaps (ACLS expiring before the end, missing TB), a
  pending background check, an ICU checklist to sign. Keep `TODAY` fixed at 24 Oct 2026.
- Simulated status changes in the world advance on a timer so the demo shows Delivered and Complete on screen.
- Add an Executive persona ("Marcus Bell, VP Operations", invented).

### Step K3: Home page and marketing copy (`HomePage.tsx`, `home.css`)
- Hero stays; sub-line adds: "From offer to first shift, with every license, record and signature in one place."
- New sections in this order: **For owners and executives** (Insights screenshot, three points: ready to work,
  revenue at risk, time to clear) with a link to `/roi`; **Ready for every facility** (requirement sets and
  assignments); **Health records and screenings**; **Skills checklists and e-signature**; **Reminders that go out on
  their own** (email and text); **Works with your stack** (HireHub, the job board, Nursys, your VMS; text only); **Audit
  ready** (reports, file as of any date, packet PDF).
- The demo guide (`DemoGuide.tsx`) gains steps for Insights, an assignment, the Messages tab and a checklist.
- Every claim follows 0.2. The footer stays.

### Step K4: Documentation
- `documentation/index.html` tour: new sections for each part, described as working.
- `documentation/tech-docs/`: architecture (new projects, the simulation seam and its guard), API (new endpoints),
  operations (`Simulation:*` settings, what each real adapter needs), and a **TODO(sim) register** page for engineers.
- Update `AGENTS.md` status tables and each touched project's `AGENTS.md`.

### Step K5: Demo video (`demo/`)
- Update `DEMO-VIDEO-PLAN.md` principle 4 to the 0.2 rules, and the project copy of the plan.
- New scenes (capture in `demo/capture/scenes.ts`, narration in `demo/voiceover.json`):
  - **s5b Insights** (Executive): tiles, sparkline, "Placements at risk" row. "Owners see what matters: who is ready to
    work, how fast people clear, and what is at risk before it costs a shift."
  - **s6b Assignment**: Lakeview ICU checklist with two gaps, "Request missing items", toast "Email and text sent".
  - **s10b Messages**: the timeline showing Delivered.
  - **s12b Checklist and signature** (clinician view): sign dialog.
  - **s14b Audit file**: date picker, PDF preview.
  - **s15b ROI**: the in-app calculator pre-filled.
- The new scenes go into the Walkthrough, the only video. No other cuts are made.
- Re-render the Walkthrough; run `npm run tts:check`.

---

## 14. Part L: tests

- Services.Core.Tests per new slice (`Method_Scenario_Expected`), including:
  `RecomputeAssignmentReadiness_LicenseExpiresBeforeEnd_AtRisk`,
  `RecomputeAssignmentReadiness_CompactLicenseFromMemberState_Met`,
  `NotificationService_SmsOptedOut_SendsEmailOnly`, `MessageDeliverySweep_Bounce_RaisesAlert`,
  `InsightsService_RevenueAtRisk_UsesDaysFromLapseToEnd`, `ClinicianFile_AsOfDate_IgnoresLaterVerifications`,
  `SimulatedVerifier_NonDemoClinician_FallsBackToManual` (the 0.1 guard), `Signature_ContentChanged_HashDiffers`,
  `ScreeningOrder_Consider_RaisesAlertNeverRejects`, `DocumentExtraction_NeverVerifies`.
- `*ControllerIT` per new controller with a 401 and a 403 test; ValidatorTests per §25.
- `UpdateCredential_ChangesExpiry_WritesRevision`, `ClinicianFile_AsOfDate_UsesRevisionThenInForce`,
  `ReadinessChange_WritesEvent`, `Reminder_OutsideQuietHours_QueuedForNextMorning`,
  `Sms_StopReply_OptsOutImmediately`, `ScreeningOrder_NoSignedDisclosure_Rejected`,
  `HealthItem_RecruiterSeat_ResultHidden`.
- Startup test: any `Simulation:*` flag on with `Deploy:DemoMode=false` refuses to start.
- Convention tests (§25) pick up every new controller, model and service automatically once each new assembly is
  `.Include<>`d; `ServiceInstallerTests` resolves every dispatcher; POCO exercise test covers each vendor `.Models` project.
- Website: Vitest for `roi.ts`, readiness display helpers, permissions; mocked Playwright specs `insights.spec.ts`,
  `assignments.spec.ts`, `messages.spec.ts`, `checklists.spec.ts`, `health.spec.ts`, `reports.spec.ts`,
  `integrations.spec.ts`, `roi.spec.ts`; extend `screens.spec.ts` and the axe audit to every new page (light/dark,
  desktop/phone).
- Live e2e: one happy path per part against the API and seeded DB.

---

## 15. Order of work and dependencies

```
A messaging ─┬─> B assignments ──> C insights ──> D ROI
             │         │
             │         ├─> E exports (file as-of needs B for "assignment start")
             │         ├─> G health/screening ──┐
             │         ├─> H checklists/sign ───┼─> J integrations (VMS needs B + packets)
             │         └─> F Nursys/compact ────┘
             └─> I document pre-fill (independent after A)
K data/site/docs/video: grows with each part; final pass at the end
L tests: with each part, not at the end
```

Suggested releases, each deployable on its own with `deploy.bat`:

1. **A + B + C + D**: the executive story (messages, assignments, Insights, ROI). Re-record the Walkthrough.
2. **E + F**: audit exports, Nursys and compact.
3. **G + H + I**: health records, checklists and signatures, document pre-fill.
4. **J**: integrations, then the full Walkthrough re-render.

---

## 16. TODO(sim) register (as planned)

| Where | What the real version needs |
|---|---|
| `Integrations.Messaging/SmtpEmailSender` | SMTP credentials, verified sending domain (SPF, DKIM, DMARC) for credentialvault.cc |
| `Integrations.Messaging/TwilioSmsSender` | Twilio account, number, A2P 10DLC brand and campaign registration |
| `RunMessageDeliverySweep` | Provider delivery/bounce webhooks instead of the simulated advance; inbound STOP handling |
| `Integrations.Licensing/NursysGateway` | NCSBN e-Notify institution enrollment and API access (eligibility unverified) |
| `Integrations.Screening/CheckrScreeningVendor` | Vendor account, API key, packages, webhooks, FCRA flow via vendor invitation |
| `Integrations.DocumentReading/DocuparseDocumentExtractor` | Docuparse integration and field rules per document type |
| `Integrations.Hirehub` standing push | HireHub to accept and build `POST /candidates/standing:batch` |
| the job board badge | Change in the reference solution to show the badge |
| `Integrations.Vms/GenericVmsConnector` | A chosen VMS and its API access per facility |

Each row also lives as a `// TODO(sim): ...` comment at the spot, and in `documentation/tech-docs/operations.html`.

---

## 17. Definition of done

- `dotnet build` and `dotnet test` pass; each part's migration applies to PostgreSQL 17 (port 5442 in production);
  MockData seeds every new table.
- `npm run verify` and the mocked Playwright suite pass, including the axe audit on every new page.
- With the `Simulation:*` flags on and demo data, every screen in parts A to J works end to end on credentialvault.cc,
  with no "coming soon", disabled or placeholder UI.
- The 0.1 guard is covered by a test and the production start-up check.
- `ROADMAP.md` shows every part's state and `PROGRESS.md` has an entry per completed step (§27).
- `grep -r "TODO(sim)"` matches section 16 exactly; every touched `AGENTS.md` lists them under Known gaps.
- Home page, documentation tour and video follow 0.2; the proof-of-concept footer is still on every page.
