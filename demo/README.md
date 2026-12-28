# Credential Vault demo video

Scripted pipeline ported from `C:\code\HireHub\demo`. Playwright drives the website (answered by the in-memory API stand-in the
e2e suite uses), a CDP screencast records the page (cursor and click ripple are drawn in-page), Remotion composes the video with
captions, section chips and brand cards, and Google's Gemini TTS voices them. The plan, shot list and narration review are in
`../DEMO-VIDEO-PLAN.md`.

## One-time setup (Windows, PowerShell)

Needs Node 22, `ffmpeg` and `ffprobe` on PATH, and Google Chrome installed (no Chrome: `npx playwright-core install chromium`, or set `CHROME_PATH`).

```powershell
cd C:\code\credentialvault\src\Nullref.CredentialVault.Website
npm ci                      # the capture imports e2e\mocked\world.ts and fixtures.ts from here
cd C:\code\credentialvault\demo
npm install
```

## Make the video

```powershell
cd C:\code\credentialvault\demo

npm run capture                  # 1. every scene -> capture\out\<id>.mp4   (about 6 minutes; builds the site first)
npm run capture -- s8 s12        #    or just some scenes (title cards s1 and s17 are drawn by Remotion, nothing to capture)

npm run tts:check                # 2. words-per-second table; fix any line marked TOO FAST in voiceover.json
make-voice.bat                   #    makes audio\Walkthrough-<id>.wav with the API key in C:\keys\gemini-tts.txt (skips files that exist); see Voice-over below

npm run render                   # 3. prepare + render the Walkthrough + poster + .srt  ->  out\
npm run studio                   #    optional: preview and scrub the video in Remotion Studio
```

Output in `out\`: `credentialvault-demo-walkthrough-voiced.mp4`,
`credentialvault-demo-poster.png`, and an `.srt`. Without audio the files are named `-silent` instead of `-voiced`, so you can review the pictures
before spending anything on TTS.

## Voice-over (the easy way: `make-voice.bat`)

The narration is `voiceover.json`; the voice files are `audio\Walkthrough-<scene>.wav`. To make them:

1. Put the Google API key on the first line of `C:\keys\gemini-tts.txt` (already there).
2. Double-click `make-voice.bat`, or in PowerShell: `cd C:\code\credentialvault\demo` then `.\make-voice.bat`.
3. It reads the key into that window only (never printed or saved), prints any line that is too fast, and makes every wav that does not exist yet. A few seconds per line.
4. `npm run render` builds the videos from the clips and the wavs. Files named `-voiced` have sound; `-silent` means no wavs were found.

| To do this | Run |
|---|---|
| Voice only what is missing (after adding a scene) | `make-voice.bat` |
| Redo one line | delete its `audio\Walkthrough-<scene>.wav`, then `make-voice.bat` |
| Redo every file (after changing the voice or style in `voiceover.json`) | `make-voice.bat redo` |

Notes:
- **Which voice.** An API key can only use Google's Chirp 3 HD voice named Kore, so the files made this way are the "fallback" voice, and `audio\_FALLBACK_CHIRP3.txt` says so. The files already in `audio\` are of this kind. Do not mix the two voices in one video: if you switch to Gemini, redo every file.
- **The Gemini voice** (the one the HireHub and NpiData videos use) needs a login instead of a key: `gcloud auth login`, then `node scripts\tts.mjs` with no key in the environment. That run first deletes every fallback wav and the marker file, then voices everything with Gemini on the project in `voiceover.json`.
- Changing the words in `voiceover.json` does not change an existing wav. Delete the wav, then run `make-voice.bat`.
- Pace: keep a line at or under 2.3 words per second. `make-voice.bat` prints `TOO FAST` lines (over 2.4); shorten them in `voiceover.json` first.
- Errors: 403 means the key is wrong, or Text-to-Speech is not enabled for the key's project. 400 usually means a line contains something the voice cannot read; reword it.

## Files

| File | What it is |
|---|---|
| `voiceover.json` | Narration, captions, section chips and per-scene length; the one video (Walkthrough) and its scene list. **Edit the words here.** |
| `capture/scenes.ts` | What the cursor does in each scene. **Edit the actions here.** |
| `capture/lib.ts` | Static site server, mocked-API browser context, screencast recorder, pointer helpers, on-screen guard, `buildPacket`. |
| `scenes.json` | Fictional host name, port, viewport, frame rate, strings that must never appear on screen. `publicUrl` (empty) is shown on the closing card. |
| `scripts/prepare.mjs` | Builds `remotion/props.json`, copies clips and audio into `public/`, writes the `.srt` files. |
| `scripts/tts.mjs`, `scripts/render-all.mjs` | Voice synthesis and rendering. |
| `remotion/` | The compositions (title and closing cards, clip with caption and section chip). |

## Notes

- **Nothing is re-seeded.** Each scene gets a fresh in-memory world; whatever a scene writes (a verified license, a packet) disappears with it.
- The site is served from `capture\.site` under the fictional host `credentialvault.example` (Chromium is told to resolve it to your machine). `capture -- --rebuild` forces a fresh site build; otherwise it rebuilds only when `src` is newer.
- `guard()` fails a take if the password, `localhost` or `127.0.0.1` is visible on screen. A failed take leaves `capture\out\<id>.fail.png`.
- Offline or no route to Google Fonts: `$env:REMOTION_OFFLINE_FONTS = "1"` before `npm run render` uses system fonts on the cards.
- Cloud workspace: set `CHROME_PATH` to the pre-installed Chromium; `remotion.config.ts` finds the pre-installed headless shell by itself.
- The first full run needs a decision on the voice (plan section 4, V3): render the three audition lines (s1, s8, s13) first.
