# Plan: Credential Vault demo video (one voiced walkthrough)

Port of the HireHub pipeline (`C:\code\HireHub\DEMO-VIDEO-PLAN.md`, `C:\code\HireHub\demo`), which was itself a port of the
npidata.cc one. Same machinery: Playwright drives the real site, a DevTools screencast records the page only (cursor and click
ripple drawn in-page), Remotion composes the video with captions, section chips and brand cards, Google's Gemini TTS voices
them, ffmpeg does the encoding. Everything lives in `demo/` at the repo root. Nothing in the API, database or website changes.

Run guide: `demo/README.md`. Narration and captions: `demo/voiceover.json`. Scene actions: `demo/capture/scenes.ts`.

---

## 0. What is different from HireHub (read this first)

| | HireHub | Credential Vault |
|---|---|---|
| Where the pictures come from | Production, `https://hirehub.cc`, re-seeded before capture | **The website running against the in-memory API stand-in** the Playwright suite already uses (`e2e/mocked/world.ts` + `fixtures.ts`). The .NET API has never been built or run (see `AGENTS.md`), so there is no honest live system to film yet. |
| Re-seeding | Required before every capture | **None.** Every scene starts from a fresh in-memory world; writes (verify a license, create and revoke a packet, acknowledge an alert) disappear when the scene ends. |
| Sign-in | `/demo` persona picker, saved `storageState` | The same fast sign-in the e2e suite uses (a session token seeded into the page). Scene s4 shows the real demo role buttons; the password form is never on camera. |
| Host name on screen | `hirehub.cc` | A reserved fictional name, `credentialvault.example`, which Chromium is told to resolve to the local static server. It is what shows in the packet link box. |
| Real names to hide | Four real job boards | None. All names (Dana Reyes, Omar Haddad, Ines Albrecht) are invented in `world.ts`. |
| Website served by | The live site | A production build of the website (`vite build`, demo mode on) served from `demo/capture/.site`. No dev server, so hot reload cannot disturb a take. |

**Consequence the narration must respect:** the footage is the real website on invented data, answered by a stand-in for the API. The video
says "proof of concept" and "invented data" on the title card, on the closing card, and in the site's own footer, which stays visible
in every staff scene. It must not be presented as a recording of a running production system.

---

## 1. Principles

1. **The video is source code.** Each scene is a script. When the UI changes: re-capture the scene (`npm run capture -- s8`), re-render. One command each.
2. **Sell the outcome, show the screen.** Each scene shows one screen doing one thing. The picture is the how, the voice is the why a staffing
   business cares: no stale paperwork, no surprise at the hospital's door.
3. **One story, one clinician.** Dana Reyes (RN) carries the day: an expiring life-support certificate, an expired Florida license, a verified Texas
   license, a reference, and the packet. Omar Haddad shows verification; Ines Albrecht shows the exclusion hit.
4. **Describe features as working; no customer results.** The expansion built the features, so the video describes them in the present tense (insights, assignments and readiness, messages, signatures and checklists, audit file, ROI estimate). It never says:
   - "AI", "smart", "automatic for every state" (automatic lookup exists only where NpiData has the state; everything else is manual with evidence);
   - "guarantees compliance", "Joint Commission approved" or "NCQA certified" (say "audit-ready", "built for Joint Commission and facility audits", "flags", "tracks", "logs");
   - any customer result, testimonial or invented time-saved figure; the ROI calculator is shown as an estimate from the viewer's own numbers;
   - partner names as logos or endorsements (none are shown); the word "simulated" never appears on screen.
5. **Fake people only.** The site's footer says it: a proof of concept, demonstration data, not a legal credentialing determination.
6. **Captions carry the story when muted; the voice carries it when not.** US spelling.

---

## 2. Length

| Video | Length | Scenes | Use |
|---|---|---|---|
| **Walkthrough** | ~3:15 | s1 to s17 (every screen below) | Home page, sales follow-up, internal demo |

There is only one video, the Walkthrough, plus a poster PNG and an `.srt`. Narration budget: <= 2.3 words per second (`npm run tts:check` flags anything above 2.4).

---

## 3. Shot list (Walkthrough)

Persona: **Admin** = Priya Natarajan (staff seat that can do everything). **Clinician** = Dana Reyes' own login.

| # | ~s | Screen (route) | On screen | Narration |
|---|---|---|---|---|
| s1 | 6 | Title card | Seal, "Know every clinician is cleared to work. Every day, not just at onboarding." | A placement is only as good as the paperwork behind it. Credential Vault keeps that paperwork current. |
| s2 | 11 | Home `/` | Hero, sample packet card, scroll to "The problem" | Licenses expire quietly, and a folder of PDFs can't tell you what changed. Credential Vault gives each clinician one live record instead. |
| s3 | 11 | Home `#how` | Collect, Verify, Watch, Share | The model is four steps: collect, verify, watch and share. |
| s4 | 12 | Sign-in `/login` | The demo role buttons, then "Start the demo as Admin" | Staff sign in with a seat that fits the job: admin, credentialer, recruiter or viewer. Clinicians get their own view. |
| s5 | 11 | Dashboard `/staff` | Four tiles, latest alerts, expiring soonest | The dashboard shows what needs a person today: what is expiring, what is waiting for a check, open alerts and exclusion hits. |
| s5b | 11 | Insights `/staff/insights` (Executive) | Ready to work, median time to clear, placements at risk | Owners see what matters: who is ready to work, how fast people clear, and what is at risk before it costs a shift. |
| s6 | 8 | Clinicians `/staff/clinicians` | Type "Reyes" into the search | Every clinician has one record. Search by name, NPI or email, and open it. |
| s7 | 14 | Dana's record, then Documents tab | Verified, Expiring, Expired badges; the evidence file | The record holds every credential with its issuer, number and expiry. Each status is a word and a symbol, never color alone. |
| s8 | 18 | Verification queue, Verify dialog (Omar, CA license) | "Try the automatic check" says a person must check it; pick Verified, attach evidence, note, Record result | Where a public source exists, the check is automatic. Where it doesn't, a credentialer looks it up, attaches the evidence and records the result. Nothing is marked verified without it. |
| s9 | 12 | Ines Albrecht, Exclusion checks | "No NPI on file" notice; OIG LEIE: Listed | Exclusion lists are checked too. A clinician with no NPI can't be matched automatically, so a person checks, and a name-only match is never confirmed on its own. |
| s10 | 12 | Alerts `/staff/alerts` | Exclusion hit, expires in 30 days, Acknowledge | Nightly checks raise alerts at 90, 60, 30 and 7 days before expiry, and for exclusion hits. Acknowledge one and it leaves the list. |
| s11 | 9 | Dana, References tab | Reference from Dr. Helen Park, received | References are requested by email. The referee answers on a private page, and staff mark the reference verified. |
| s12 | 18 | Packets `/staff/packets?clinician=c-dana` | Tick both credentials, title, recipient, Create packet link; the one-time link | To share, pick the verified credentials, name the recipient and create the link. It is shown once, and it expires. |
| s13 | 13 | The hospital's browser, `/p/<token>` | The packet page: status, credentials, no sign-in | The hospital opens the link with no account and sees live status for only what was shared, not a folder of copies. |
| s14 | 17 | Dana, Packets tab | Access log (two views), Revoke, then the link: "This link cannot be opened" | Every view is logged, and the link can be revoked at any moment. After that, the link simply stops working. |
| s15 | 11 | Clinician view `/me` | "Needs your attention", Upload a file | Clinicians sign in to see what is missing or expiring, and upload the renewed document themselves. |
| s16 | 9 | Staff `/staff/seats` | Roles, "New setup link" | Admins add staff seats, set a role, and send a one-time setup link. |
| s17 | 6 | Closing card | "Checked. Watched. Shared." | Credential Vault: checked, watched and shared. A proof of concept, on invented data. |

Deliberately left out: password reset, the referee form itself (`/r/:token`), editing a credential, clinician create by NPI, the
dark theme, the HireHub / job board standing endpoints (not connected), the 200-clinician seed (the stand-in has three).

---

## 4. Decisions to confirm

| # | Decision | Recommendation |
|---|---|---|
| V1 | Footage source | **Stand-in API, as built.** Once the .NET API runs and the seeded database exists (`MockData.TestHarness`), the scenes can be pointed at it: replace `newSession` in `capture/lib.ts` with a real sign-in against `http://localhost:6250`, and the scene names with names from the seed. Until then a "live" recording would be a fiction. |
| V2 | End card address | None yet (`publicUrl` in `demo/scenes.json` is empty). Add the demo site's address there once it exists and re-render; the closing card shows it automatically. |
| V3 | Voice | Same Gemini voice (`Kore`, project `cosmic-dialect-512206-p1`) as HireHub and NpiData, for a family sound. Audition on s1, s8 and s13 before the full run. |
| V4 | Look of the cards | The site's own tokens: seal blue `#2a44a8`, ink `#111a28`, Source Serif 4 headings, Public Sans text, the seal mark. |
| V5 | Window size | 1440x810 at device scale 1.333, which gives crisp 1080p output with readable text. |
| V6 | Theme | Light for every scene; the demo guide panel is hidden. |

---

## 5. Open items and known limits

- The voiced renders need Google credentials; none were available when this was built, so **the audio step has not been run**. Everything else (capture of all 15 scenes, prepare, a Remotion render) was run.
- Scene clips run 7 to 18 seconds of action; the narration is shorter than the action in s8, s12 and s14, so the voice ends before the picture does. Lengthen those lines in `voiceover.json` if the silence bothers you.
- Fonts (Public Sans, Source Serif 4) load from Google Fonts for both the site and the cards. Offline: the site falls back to system fonts, and `REMOTION_OFFLINE_FONTS=1` does the same for the cards.
- The mocked world is frozen at 24 Oct 2026 (`TODAY` in `world.ts`), so dates on screen ("In 19 days") are consistent with each other whatever the real date is. Nothing needs re-seeding.
- Re-capture a scene after any UI change that touches its selectors; a failing take writes `capture/out/<id>.fail.png`.
