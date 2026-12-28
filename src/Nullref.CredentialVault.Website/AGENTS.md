# AGENTS.md

## What this is

`Nullref.CredentialVault.Website`: React 18 + Vite + TanStack Query + React Router, dev server on port 5694, `/api` proxied to the API on 6250. Not in the `.slnx`. A proof of concept: every page footer says so, and no real clinician data belongs here.

Master rules: [`../AGENTS.md`](../AGENTS.md). Frontend standard: section 26 of `C:\code\standards.md`.

## Status (honest)

`npm run verify` (check:api, typecheck, lint, unit tests, build) passes (27 Oct 2026). The **mocked** Playwright suite (`e2e/mocked`, about 230 tests) passes in a real Chromium. It has **never run against the real API** (nothing .NET was built), and the **live** suite (`e2e/live`) has never run.

## End-to-end tests

- `e2e/mocked/` (`npm run test:e2e`, Playwright project `mocked`): a real browser against the Vite dev server, with `/api/v1/**` replaced by an in-memory `World` (`world.ts`, installed through `context.route`). Hermetic: no API, no database. It proves the site (flows, permissions, copy, screens), **not** the API or the wire contract; `World` is typed from the generated `types.ts`, so it can drift from the real API.
  - `staff-day.spec.ts`: wrong password, dashboard figures, verify through the queue (evidence required), search, build a packet, a hospital opens it in a second context, revoke, link refused. Plus acknowledging an alert.
  - `staff-seats.spec.ts`: admin adds a seat, the person sets their own password from the one-time link, signs in, link is single use, seat is switched off; a viewer never sees the screen.
  - `roles.spec.ts`: viewer seat, clinician, signed out, sign out.
  - `screens.spec.ts`: writes screenshots to `e2e-screens/` (gitignored) in light/dark and desktop/phone, for review by eye.
  - `/features` (`FeaturesPage`): the one-line list of every capability; add a line there when a feature ships.
  - Audit and coverage specs (`screens-audit` now covers 45 screens including Insights, assignments, facilities, messages, templates, statements, the VMS section and the clinician checklist, `auth-flows`, `clinicians`, `credentials`, `evidence`, `packets`, `work-queues`, `dialogs-and-seats`), with `fixtures.ts` and `audit.ts`. The first audit found a set of defects, all since fixed and now guarded by these tests. Findings and fixes are in `e2e/FINDINGS.md`. Needs the `@axe-core/playwright` dev dependency.
- `e2e/live/` (`npm run test:e2e:live`, project `live`): needs the real API and the seeded MockData database, nothing mocked. Start the API, run the MockData harness, then `npm run test:e2e:install` once.
- If the Playwright version does not match the installed browser build, set `CHROMIUM_PATH` to a Chromium executable; `playwright.config.ts` passes it as the launch path.

## Design system

Tokens live in `src/index.css` (light, plus `[data-theme='dark']`). Public Sans for the interface, Source Serif 4 for titles (Google Fonts, `index.html`). Seal-blue accent, ink sidebar, cool paper background. The Seal mark (`components/Seal.tsx`) is the one distinctive element; icons are in `components/icons.tsx`. Status colours are used only for status, always with a glyph and label. Table rows with a bad or warning badge get a status rail via `:has()`. Layouts: sidebar shell for staff and clinicians (collapses at 960px, phone table tweaks at 640px), split login, letterhead public packet.

## Layout

- `src/lib/api-schema.d.ts`: **generated** (`npm run generate:api` from the committed `openapi.json`); never edit by hand. `npm run check:api` fails when it drifts. `src/lib/types.ts`: aliases of `Schemas['Name']` under the names the components use, plus the generic `Paged<T>`/`Listed<T>` envelopes and the query-string shapes. Generated collections are optional, so read them with `?? []`. Every part regenerates `openapi.json` and this client in the same commit as its endpoints.
- `src/lib/api.ts`: one function per endpoint, `ApiError`, `toQueryString` (PascalCase keys, repeated keys for lists). Fires `UNAUTHORIZED_EVENT` only on 401/423 for an authenticated request; **403 never signs out** (it means the seat lacks the permission).
- `src/lib/queries.ts`: the single `queryKeys` factory and every query/mutation hook, with invalidation. Pages never call `api.ts` directly (the document download is the one exception, it returns a blob).
- `src/auth/`: `AuthProvider` (token in `sessionStorage`, sign-in is login then `GET auth/me`), `useAuth`, `useMe`, and the guards `RequireStaff`, `RequireClinician`, `RequirePermission`. Guards are convenience; the API is the authority.
- `src/lib/permissions.ts` (`can`), `status.ts` (label, tone and glyph per status, so colour is never the only signal), `format.ts` (dates are parsed by hand and shown in UTC), `theme.tsx` (light/dark via `[data-theme='dark']`).
- `src/components/`: `ui.tsx` (ErrorNotice, Empty, Field, Dialog, ConfirmDialog, Pager, Tile), `StatusBadge`, `Shells`, and `vault/*` sections shared by the staff detail page and the clinician's own page.
- Loading skeletons: `Skeleton.tsx` (the framework: `SkeletonRegion`, `Skeleton`, `SkeletonTable`, `SkeletonList`, `SkeletonFieldset`, `SkeletonField`, `SkeletonText`), `skeleton.css` (shimmer, from the theme tokens, off under `prefers-reduced-motion`), `PageSkeletons.tsx` (page-sized shapes: `PageSkeleton`, `ClinicianPageSkeleton`, `PacketPageSkeleton`, `FormCardSkeleton`, `BootSplash`) and `AppShellSkeleton` in `Shells.tsx` (session restore). `Tile` takes `loading`.
- `src/pages/`: lazy routes. Staff: Dashboard, Clinicians, ClinicianDetail (tabs), VerificationQueue, Alerts, PacketBuilder, Staff. Clinician: MyCredentials. Public: PublicPacket (`/p/:token`), RefereeForm (`/r/:token`), login and password pages. The reset page sends the email with the token (the API requires it); a link that carries `&email=` pre-fills it, otherwise the page asks.

## Rules to keep

- Irreversible actions (remove credential, delete file, revoke packet) go through `ConfirmDialog` with the consequence spelled out.
- Every list has loading, error (with retry) and empty states. The loading state is a skeleton shaped like the content (real headings and column headers, shimmering values, rows as tall as real ones), never a bare spinner or a `\u2026` placeholder. Give a table a `SkeletonTable` with its real headers; a new page or section needs one too. Skeletons appear after a 120ms delay so a fast response never flashes one, and a region announces "Loading" once (nested regions collapse into one).
- Lazy pages suspend inside the shells (`Suspense` around the `Outlet`), so the sidebar stays on screen while a page's code loads.
- A packet link is shown once at creation; the token is never stored.
- Public routes use `retry: false` and `staleTime: Infinity` so a bad or expired link is not hammered.

## Known gaps

- The alert endpoints are staff-only, so a clinician's "needs attention" list is derived from their own credentials, not from alerts.
- Staff seats screen (`/staff/seats`, admin only) adds, edits and issues one-time setup links; there is no delete (deactivate instead) and no audit trail of who changed a seat.
- Expected API behaviours assumed from the plan, not observed: `order=field,direction` sorting, 201 vs 200 on create, generated MediatR request names.

## Commands

`npm install`, `npm run dev`, `npm run verify` (typecheck, lint, test, build), `npm run test:e2e` (mocked), `npm run test:e2e:live`. On a machine with a small `TMPDIR`, point `TMPDIR` somewhere with room before running Vitest.

## Assignment screens (Part B3)

- Types, api functions, hooks and status displays for facilities, requirement sets and assignments are in `lib/types.ts`, `api.ts`, `queries.ts`, `status.ts` (`READINESS_STATUS`, `ASSIGNMENT_STATUS`, `GAP_KIND`). A requirement-set edit invalidates assignments and alerts, because the server recomputes readiness.
- Routes: `/staff/assignments` and `/staff/assignments/:id` (AssignmentView), `/staff/facilities` and `/staff/facilities/:id` (FacilityView). Writes are gated by AssignmentEdit and FacilityEdit; bill rate and hours show only with AssignmentRates (Admin until the Executive role exists).
- Shared pieces are in `components/vault/AssignmentParts.tsx` (checklist table, form dialog, list) and `RequirementSetDialog.tsx`. The checklist is read live from the API and never cached in state.
- The credential form has a Sub-type box with suggestions (`SUB_TYPE_SUGGESTIONS`); facilities ask for ACLS and BLS by name.
- The mocked kit computes each checklist from `world.credentials` on every read, so a test changes a credential and reloads to see readiness move. It holds `scenario.facilities`, `requirementSets`, `assignments`.

## Insights screen (Part C3)

- `/staff/insights` (InsightsView: Admin and the Executive seat) is `pages/staff/InsightsPage.tsx`. Executive sign-in lands there (`homePath` in `lib/permissions.ts`); everyone else lands on `/staff`. The brand and period (`days`, `brand`) live in the address.
- Figures come from `GET insight/summary`; each tile also reads `insight/trend` for its sparkline. Every tile links to the rows behind it (`linkPath`). `lib/insight.ts` formats a figure by unit and judges a change by the metric's `goodDirection` (revenue at risk falling is good).
- Revenue figures are hidden unless the seat holds `AssignmentRates`. The Executive seat holds it.
- Charts are hand-rolled SVG or markup in `components/charts/` (`Sparkline`, `LineChart`, `BarChart`); they use theme tokens only and carry a hidden table or list for screen readers. No chart library.
- The mocked kit has an `executive` seat (`executive@test.com`) and answers the three insight endpoints; `insights.spec.ts` covers it.

## ROI calculator (Part D)

- `lib/roi.ts` is the arithmetic (pure, tested in `roi.test.ts`): revenue recovered = placements x days saved x hours per week / 7 x bill rate; margin; capacity freed from the automation share (capped at 90%); incident cost avoided (share caught is the visitor's estimate); payback. Change the formula there and the "How we calculate this" text in `components/RoiCalculator.tsx` together.
- Public `/roi` (`pages/RoiPage.tsx`) starts blank and quotes two sourced industry figures with links (BlueHive, Medwave), each described as a vendor's figure. In-app `/staff/insights/roi` (`pages/staff/RoiPage.tsx`, InsightsView) opens pre-filled from a year of Insights and the latest 100 assignments.
- Every output says it is an estimate from the numbers entered; never add a customer result. The "Download as PDF" button waits for Part E's PDF service.

## Audit file (Part E2)

- The clinician page has an "Audit file" button (ReportExport) opening `components/vault/AuditFileDialog.tsx`: a date picker, an on-screen table of the credentials as they stood that day, and Download PDF. The chosen day is sent as `daysAgo` (`daysBack`, UTC). `downloadFile` in `lib/api.ts` fetches any file endpoint with the bearer token and saves it; file endpoints that name their type need `accept`, which it sets to `*/*`.

## Messaging screens (Part A4)

- Message hooks are in `lib/queries.ts`; `useMessages` and `useMessageCounts` refetch every 15 seconds so delivery status updates by itself.
- `components/Toast.tsx` (`ToastProvider`, `useToast`) is the confirmation pattern. Its region has no `role="status"`, because notices on pages already use that role and tests find them by role.
- Routes: `/staff/messages` (MessageView), `/staff/settings/templates` (TemplateEdit), `/me/settings` (clinician). The clinician page has a Messages tab; the nav has a Settings link for clinicians.
- The mocked e2e kit (`e2e/mocked/fixtures.ts`) holds `scenario.messages`, `templates` and `smsOptIn`, and answers the message endpoints. Add any new tab or nav link to the existing tab/nav assertions.
- Playwright here needs the preinstalled Chromium; if the version differs, symlink the browser folders under `/opt/pw-browsers`.

## Packet PDF (Part E3)

`PublicPacketPage` has a plain "Download PDF" link (`packetPdfUrl(token)`, anonymous, the token is the credential). The staff packets list has a "Download PDF" button using `downloadPacketPdf`. The mock serves both; Playwright cannot intercept an anchor download, so the spec asserts the link's `href` instead of saving a file.

## Reports (Part E4)

`/staff/reports` (`ReportExport`): one card per report from `lib/reports.ts` (`REPORTS`, `reportQuery`, tested in `reports.test.ts`), each with its parameters and Download CSV / PDF through `downloadReport`. An Admin (`StaffView`) also sees Recent exports from `GET report-export`. The ROI calculator's "Download as PDF" opens the browser's print dialog (print stylesheet in `index.css`); the formula lives in TypeScript, so there is no server-side ROI PDF. The mock's query keys arrive capitalised, so `fixtures.ts` reads them case-insensitively.
- Part F4 (Nursys and the compact): a nurse's state license can be checked without an NPI (`isNurseProfession`, mirrors the server rule); the Verify dialog says "Check Nursys" for nurses; the credential grid shows "Checked through Nursys" (from `CredentialModel.latestCheckSource`) and "Multistate (compact) · TX"; the credential editor offers "Multistate license" only for a state license with a blank or RN/LPN/LVN sub-type from an implemented compact state (`useCompactJurisdictions`, `GET compact-jurisdiction`); the assignment checklist shows `matchNote`. The home page lists Nursys checks and compact recognition under automated. Mocks: `compact-jurisdiction` (TX, FL implemented; MA not) in `world.ts` and `fixtures.ts`; Dana's TX license is multistate and Nursys-checked. Specs: `e2e/mocked/nursys.spec.ts`.
- Part G3 (health and screening): a "Health & screening" tab on the clinician page (`HealthSection`, `CredentialView`): health credentials grouped as Immunizations, TB tests, Drug screen, Background check, Fit test, Physical exam (`HEALTH_GROUPS`) with result, date, expiry, status and evidence; a restricted row (`isRestricted`, seat without `HealthRecordView`) shows only "On file" and the status. Staff with `ScreeningOrder` get "Order background check" and "Order drug screen" (a background check needs the authorization checkbox, until the signature feature in Part H records it); orders show a live timeline (Ordered, Invited, In progress, Complete with the outcome) because `useScreeningOrders` polls every 4 s while one is open, and `useRefreshWhenScreeningFinishes` refreshes credentials and assignments when one finishes. The clinician's `/me` page has the same section with "Upload your record". The credential editor shows Result and Result date for health types, with sub-type choices from `health-item-type`. Admin page `/staff/settings/health-items` (`TemplateEdit`) edits validity rules. Mocks: `health-item-type` and `screening-order` in `fixtures.ts` (an order advances one stage per read; `HealthRecordView` decides whether the outcome shows). Specs: `e2e/mocked/screening.spec.ts`.
- Part H4 (signatures, checklists, attestations): a clinician's `/me` page has `MyAgreementsSection` (skills checklists to start or continue, the background check disclosure to read and sign, a table of statements to sign). `/me/checklists/:id` (`pages/clinician/ChecklistPage.tsx`) is one section per screen with a progress bar, answers saved 600 ms after each rating (and when leaving), a review screen, then `SignDialog` (typed name is the signature; a drawn mark in `SignaturePad` is optional; the consent words sit next to the button and must be ticked). Staff get a Checklists tab (`ChecklistsSection`, `ChecklistView`): send (`ChecklistAssign`), Review (`ChecklistReview`: accept puts a verified Skills checklist on file, or send back with a required note), PDF download, and "Ask to sign" for statements. Admin `/staff/settings/attestations` (`TemplateEdit`, linked from the message templates page) edits statements (new wording asks everyone to sign again) and lists checklists read-only; **editing checklist items has no screen** (the API supports it; add one when needed). The order dialog hides the paper-copy checkbox when the clinician has signed the disclosure. Mocks: `scenario.checklistTemplates/checklists/attestationTemplates/attestationSignatures/fcraSignature`; specs `checklists.spec.ts`. The clinician tab list now has nine tabs.
- Part I (pre-fill from documents): `DocumentsSection` opens `components/vault/ExtractionPanel.tsx` after an upload succeeds (`useExtraction`, `useAcceptExtraction`, `useDismissExtraction`). The panel fills its fields once from the reading (state set during render, not in an effect, to satisfy the lint rule) and closes itself when nothing was read. Accepting files an Unverified credential; verification stays a staff action. Mocks: `readFileName`, `scenario.extractions`; the demo reader reads the file name (`license-TX-RN-12345-2027-01-31.pdf`). Specs: `e2e/mocked/extraction.spec.ts`.
- Part J1 (integrations page): `/staff/integrations` (`pages/staff/IntegrationsPage.tsx`, `IntegrationView`; "Push now" needs `IntegrationManage`) shows one card per connection (HireHub, the job board, Vendor management systems) with Connected, last activity, items and failures in the last 7 days and recent errors, refreshed every 15 s. The clinician page header adds "In HireHub as candidate · Standing: Verified" when the seat holds `IntegrationView`. The staff sidebar now has 13 links, so `.sidenav` scrolls inside the sidebar (the sign-out button stays on the dark background). Mocks: `scenario.hirehubPushes`; specs `integrations.spec.ts`.
- Part J2 (partner keys): the integrations page ends with `PartnerKeysSection` (`components/vault/PartnerKeysSection.tsx`): a table of keys (name, first characters, last used, Active or Revoked), "Issue a key" (the key appears once in a dialog, selectable, with "I have copied it") and "Revoke" behind a `ConfirmDialog` (both need `IntegrationManage`), and the badge snippet. Mocks: `scenario.partnerKeys`; specs in `integrations.spec.ts`.
- Part J3 (VMS): the assignment page ends with `components/vault/VmsSection.tsx` (`useVmsSubmissions` polls every 4 s while one is Submitted; `useSubmitToVms`). "Submit to VMS" needs `AssignmentEdit`, an open assignment and Ready; a facility with no VMS says so. `VMS_STATUS` in `lib/status.ts`. Mocks: `scenario.vmsSubmissions` (handler sits after `assignmentView`, which is a const); code `VMS-LAKE-02` answers NeedsInfo. Specs: `e2e/mocked/vms.spec.ts`.
- Part K2 (mocked world): `addLakeviewStory(scenario, world)` in `e2e/mocked/fixtures.ts` adds Dana's story on request (fictional "Lakeview Regional", Orlando, code `VMS-LAKE-02`, an ICU set whose ACLS line expires before the end and whose TB line is missing, a background check in progress, an ICU checklist to sign). It is opt-in so the default world, which other specs count on, is unchanged. The Executive persona is "Marcus Bell". Simulated statuses already advance on reads (`polls` for screening, `reads` for VMS). Specs: `e2e/mocked/lakeview.spec.ts`.
- Part K3 (home page): `HomePage.tsx` gains the hero sub-line, "For owners and executives" (an invented-data `InsightsIllustration`, link to `/roi`) and "Everything between the offer and the first shift" (`FEATURES`: facilities, health and screening, checklists and e-signature, reminders, works with your stack, audit ready). Copy follows plan 0.2: features described as working, no customer results, no guarantees, partner names as text only; the proof-of-concept footer stays and every illustration is captioned as invented. `DemoGuide` adds Insights, assignment and Messages steps. Spec: `e2e/mocked/home.spec.ts` (section order, banned words, captions).
