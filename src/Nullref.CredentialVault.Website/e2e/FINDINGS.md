# E2E findings

Written by the end-to-end pass over every screen. Run with `npm run test:e2e`. All of these run against the mocked API, so they show what the **site** does, not the real API.

**Status: every finding below is fixed in the app source, and each now has a test that fails if it comes back.** The first run of the suite found them as expected failures; the fixes were then made and the markers removed.

New dependency (dev only): `@axe-core/playwright`.

Not run: `e2e/live` (it needs the .NET API and seeded database, which were not available).

## Coverage

| Spec                        | What it hits                                                                                                        |
| --------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| `screens-audit.spec.ts`     | Every screen, as every role: one `h1`, a title, a clean console, axe in light and dark, no sideways scroll at 375px |
| `auth-flows.spec.ts`        | Sign in, forgot and reset password, deep links, session expiry, lock-out                                            |
| `clinicians.spec.ts`        | List, search, paging, add, record tabs                                                                              |
| `credentials.spec.ts`       | Add, verify, remove, expiry copy                                                                                    |
| `evidence.spec.ts`          | Documents, exclusion checks, references, the referee form                                                           |
| `packets.spec.ts`           | Builder, picker, create, links, revoke, access log                                                                  |
| `work-queues.spec.ts`       | Dashboard, verification queue, alerts, navigation                                                                   |
| `dialogs-and-seats.spec.ts` | Dialog keyboard behaviour, staff seats                                                                              |

## Bugs (all fixed)

| ID         | Where                                                | What happened                                                                                                                                       | What was changed                                                                                     |
| ---------- | ---------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| B-NAV-1    | Sign-in                                              | A deep link such as `/staff/packets?clinician=c-dana` lost its query string after sign-in                                                           | The guards now carry the search string in the redirect state                                         |
| B-FORM-1   | Add clinician, add or edit credential, create packet | A double click sent two requests; the second returned 409 and left the dialog open although the item existed, or a duplicate credential was created | New `useSubmitOnce` guard in `ui.tsx`, used by those three forms                                     |
| B-LIST-1   | Clinicians list                                      | `?page=99` showed an empty list with no pager                                                                                                       | The pager now also shows on an empty page, and Previous clamps to the last real page                 |
| B-REF-1    | Referee form                                         | A blank form could be submitted as a reference                                                                                                      | A blank form now asks for at least one answer, or for "I would rather not give a reference"          |
| B-COPY-1   | Clinician "My credentials", public packet            | "expires In 19 days" and "1 of 1 need attention"                                                                                                    | New `expiryPhrase` helper; singular "needs" when there is one                                        |
| B-COPY-2   | Reset password, referee form                         | A 401 showed the bare word "Unauthorized"                                                                                                           | Those two calls turn a 401 into "This link has expired or has already been used. Ask for a new one." |
| B-DLG-1    | Every dialog                                         | Focus was pulled out of the field you were typing in whenever the parent re-rendered                                                                | `Dialog` keeps the latest `onClose` in a ref, so its focus effect runs once, on open                 |
| B-DLG-2    | Every dialog                                         | Tab walked out into the page behind                                                                                                                 | `Dialog` now keeps Tab and Shift+Tab inside                                                          |
| B-A11Y-1   | Public pages, login, home                            | axe: the notice banner and the login side panel were outside any landmark; the home page jumped from `h1` to `h3`                                   | The banner is a labelled region, the panel is an `aside`, and the sample packet name is a paragraph  |
| B-A11Y-2   | Documents tab                                        | A keyboard user could not start an upload                                                                                                           | "Upload a file" is a real button that opens the file chooser                                         |
| B-LAYOUT-1 | Tables at 375px                                      | The page scrolled sideways                                                                                                                          | `contain: paint` on `.table-wrap`                                                                    |

## Gaps (all fixed)

| ID        | Where             | What was missing                                                                                                                         | What was changed                                                                                              |
| --------- | ----------------- | ---------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------- |
| G-ERR-1   | Everywhere        | A dropped network showed the browser's "Failed to fetch"                                                                                 | `api.ts` turns a failed `fetch` into "Could not reach Credential Vault. Check your connection and try again." |
| G-LIST-1  | Clinicians        | Inactive clinicians could not be listed                                                                                                  | An "Include inactive clinicians" checkbox (`?inactive=1`)                                                     |
| G-LIST-2  | Clinicians search | One request per keystroke                                                                                                                | The box waits 300 ms after the last key                                                                       |
| G-LIST-3  | Queue, alerts     | Paging was not in the address                                                                                                            | Page, type and the acknowledged toggle are in the URL                                                         |
| G-FORM-1  | Forms             | The same validation message was shown beside the field and again in a banner; a clinician added with only an email had a blank name link | `ErrorNotice` stays quiet for field errors; the list, record and picker fall back to the email address        |
| G-NAV-1   | Clinician record  | The selected tab was not in the URL, and arrow keys did not move between tabs                                                            | `?tab=` in the address; roving tabindex with Left, Right, Home and End                                        |
| G-DASH-1  | Dashboard         | "Expiring in 30 days" and "Exclusion hits" opened unfiltered lists                                                                       | The first scrolls to the expiring list; the second opens Alerts filtered to exclusion hits                    |
| G-ALERT-1 | Alerts            | An alert linked only to the person; no type filter                                                                                       | A "View credentials" link, plus a type filter                                                                 |
| G-PKT-1   | Packet builder    | The picker showed only the first eight people                                                                                            | The picker has a pager                                                                                        |
| G-DLG-1   | Every dialog      | Clicking outside closed it and threw away what you had typed                                                                             | Outside clicks are ignored once anything has been edited; Escape and Cancel still work                        |
| G-SEAT-1  | Staff seats       | Deactivating a seat had no confirmation                                                                                                  | A confirmation states that the person is signed out on their next request                                     |

## Other observations

- Not fixed, and not a bug in the site: the console shows React Router v7 future-flag warnings, which the tests filter out. Opt in to the flags when you upgrade.
- Page titles are checked for presence only.

## How the suite is built

- `fixtures.ts` layers a second route handler on top of the unchanged `world.ts`. Later routes win and `route.fallback()` hands everything else to the original, so existing tests are untouched.
- It adds permission checks for verification and packet creation (mirroring `RolePermissions.cs`), and honours the alert `Order` parameter.
- The run needs a Chromium that matches the Playwright version. Set `CHROMIUM_PATH` if the downloaded browser does not.
- A full run takes about ten minutes on a slow machine. One test (`a seat switched off while signed in…`) timed out once under full load and passed three times on its own. Raise its timeout if it recurs.
