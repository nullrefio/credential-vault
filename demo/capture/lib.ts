// Capture helpers: static site server, mocked-API browser context, CDP screencast recorder (pausable), in-page cursor,
// stepped pointer helpers and the on-screen guard. Ported from C:\code\HireHub\demo\capture\lib.mjs.
//
// Unlike HireHub (captured against production), Credential Vault's .NET API has never been built or run, so the only honest
// source is the website with the in-memory API stand-in the Playwright suite already uses (e2e/mocked/world.ts + fixtures.ts).
// Every request to /api/v1 is answered by that stand-in inside the browser. Nothing is persisted, so there is no re-seed step:
// each scene starts from a fresh World.
import { chromium, type Browser, type BrowserContext, type Locator, type Page } from 'playwright-core'
import fs from 'node:fs'
import http from 'node:http'
import path from 'node:path'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { install, Scenario, EMAIL, World, type Seat } from '../../src/Nullref.CredentialVault.Website/e2e/mocked/fixtures'

const here = path.dirname(fileURLToPath(import.meta.url))
export const root = path.resolve(here, '..')
export const website = path.resolve(root, '../src/Nullref.CredentialVault.Website')
export const cfg = JSON.parse(fs.readFileSync(path.join(root, 'scenes.json'), 'utf8'))
export const PORT = Number(process.env.DEMO_PORT || cfg.port)
// A reserved, obviously fictional host name: it is what shows in the packet link box. Chromium is told to resolve it to this machine.
export const HOST = cfg.host as string
export const BASE = `http://${HOST}:${PORT}`
export type { Seat }
export { World }

/** A status badge by its label ("Verified", "Listed", "Exclusion hit"). Matches the badge, never an <option> with the same words. */
export const badge = (page: Page, text: string | RegExp) => page.locator('.badge', { hasText: text }).first()

export const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms))

// ---- the site -----------------------------------------------------------------
const siteDir = path.join(root, 'capture/.site')

/** Builds the website (demo mode on) into capture/.site unless that is already newer than the source. */
export function buildSite(force = false) {
  const stamp = path.join(siteDir, 'index.html')
  const newest = (dir: string): number =>
    fs.readdirSync(dir, { withFileTypes: true }).reduce((m, e) => {
      if (e.name === 'node_modules' || e.name === 'dist') return m
      const p = path.join(dir, e.name)
      return Math.max(m, e.isDirectory() ? newest(p) : fs.statSync(p).mtimeMs)
    }, 0)
  if (!force && fs.existsSync(stamp) && fs.statSync(stamp).mtimeMs > newest(path.join(website, 'src'))) return
  console.log('building the website into capture/.site ...')
  const r = spawnSync('npx', ['vite', 'build', '--outDir', siteDir, '--emptyOutDir'], {
    cwd: website,
    stdio: 'inherit',
    shell: true,
    env: { ...process.env, VITE_DEMO_MODE: 'true' },
  })
  if (r.status !== 0) throw new Error('vite build failed (run npm ci in src/Nullref.CredentialVault.Website first)')
}

const TYPES: Record<string, string> = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.svg': 'image/svg+xml', '.png': 'image/png', '.ico': 'image/x-icon', '.json': 'application/json', '.woff2': 'font/woff2' }

/** Serves capture/.site with single-page-app fallback. No dev server, so no hot reload can disturb a take. */
export function serveSite(): Promise<http.Server> {
  const server = http.createServer((req, res) => {
    const url = decodeURIComponent((req.url || '/').split('?')[0])
    let file = path.join(siteDir, url)
    if (!file.startsWith(siteDir) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) file = path.join(siteDir, 'index.html')
    res.writeHead(200, { 'content-type': TYPES[path.extname(file)] || 'application/octet-stream' })
    fs.createReadStream(file).pipe(res)
  })
  return new Promise((resolve) => server.listen(PORT, '127.0.0.1', () => resolve(server)))
}

// ---- browser ------------------------------------------------------------------
export async function launch(): Promise<Browser> {
  const args = ['--hide-scrollbars', `--host-resolver-rules=MAP ${HOST} 127.0.0.1`, '--force-device-scale-factor=' + cfg.viewport.deviceScaleFactor]
  if (process.env.CHROME_PATH) return chromium.launch({ executablePath: process.env.CHROME_PATH, args: [...args, '--no-sandbox'] })
  // Installed Chrome first (no download needed on a normal desktop), then Playwright's own Chromium.
  try {
    return await chromium.launch({ channel: 'chrome', args })
  } catch {
    return chromium.launch({ args })
  }
}

// Cursor + click ripple drawn inside the page so they land in the screencast.
const CURSOR_INIT = `(() => {
  if (window.__demoCursor) return; window.__demoCursor = true;
  const mk = () => {
    const c = document.createElement('div');
    c.style.cssText = 'position:fixed;left:0;top:0;width:26px;height:26px;z-index:2147483647;pointer-events:none;transform:translate(-100px,-100px);filter:drop-shadow(0 2px 3px rgba(0,0,0,.35))';
    c.innerHTML = '<svg width="26" height="26" viewBox="0 0 24 24"><path d="M3 2l7.5 19 2.6-7.9L21 10.5z" fill="#fff" stroke="#111" stroke-width="1.6" stroke-linejoin="round"/></svg>';
    document.documentElement.appendChild(c);
    addEventListener('mousemove', e => { c.style.transform = 'translate(' + e.clientX + 'px,' + e.clientY + 'px)'; }, true);
    addEventListener('mousedown', e => {
      const r = document.createElement('div');
      r.style.cssText = 'position:fixed;z-index:2147483646;pointer-events:none;border-radius:50%;border:3px solid #2a44a8;width:12px;height:12px;left:' + (e.clientX - 6) + 'px;top:' + (e.clientY - 6) + 'px;opacity:.9;transition:all .5s ease-out';
      document.documentElement.appendChild(r);
      requestAnimationFrame(() => { r.style.width = '56px'; r.style.height = '56px'; r.style.left = (e.clientX - 28) + 'px'; r.style.top = (e.clientY - 28) + 'px'; r.style.opacity = '0'; });
      setTimeout(() => r.remove(), 600);
    }, true);
  };
  if (document.documentElement) mk(); else addEventListener('DOMContentLoaded', mk);
})();`

// Light theme, no demo guide (it covers the corner of every screen), no sign-in token unless the scene asks for a seat.
const PAGE_INIT = `
try { localStorage.setItem('credentialvault:theme', 'light'); } catch {}
try { localStorage.setItem('credentialvault:demo-guide', JSON.stringify({ done: [], open: false })); } catch {}
(() => { const add = () => { const s = document.createElement('style'); s.textContent = '.demo-fab,.demo-guide{display:none!important}'; document.documentElement.appendChild(s); }; if (document.documentElement) add(); else addEventListener('DOMContentLoaded', add); })();
`

export interface Session {
  context: BrowserContext
  page: Page
  world: World
  scenario: Scenario
}

/** A fresh browser context with the API stand-in installed. Pass a `world` to share state between contexts (staff and hospital). */
export async function newSession(browser: Browser, opts: { seat?: Seat; world?: World } = {}): Promise<Session> {
  const v = cfg.viewport
  const context = await browser.newContext({
    viewport: { width: v.width, height: v.height },
    deviceScaleFactor: v.deviceScaleFactor,
    reducedMotion: 'no-preference',
    timezoneId: 'UTC', // the stand-in's timestamps are UTC and the app prints them as UTC
    locale: 'en-GB',
    colorScheme: 'light',
    acceptDownloads: true,
  })
  const world = opts.world ?? new World()
  const scenario = new Scenario()
  // Evidence on file for Omar Haddad's California license, so the verification scene has something to attach (the seed has one for Dana only).
  scenario.docs.push({ credentialDocumentId: 'd-omar-1', clinicianId: 'c-omar', credentialId: null, fileName: 'ca-board-lookup.png', contentType: 'image/png', sizeBytes: 164_300, uploadedTimestamp: '2026-10-24T09:05:00' } as never)
  await install(context as never, world, scenario)
  await context.addInitScript(PAGE_INIT)
  if (opts.seat) {
    // The same fast sign-in the Playwright suite uses: the token the app reads on load. The password form is never on camera.
    await context.addInitScript((token: string) => {
      try {
        window.sessionStorage.setItem('credentialvault:token', token)
      } catch {
        /* ignore */
      }
    }, `tok-${EMAIL[opts.seat]}`)
  }
  await context.addInitScript(CURSOR_INIT)
  const page = await context.newPage()
  return { context, page, world, scenario }
}

// Pausable CDP screencast -> frames -> mp4 (variable frame timing via the concat demuxer).
export class Rec {
  page: Page
  name: string
  frames: { file: string; t: number }[] = []
  paused = false
  dir: string
  shift = 0
  lastRaw: number | null = null
  lastOut = 0
  resumeFlag = false
  base: number | null = null
  cdp: any
  t0 = 0
  pAt = 0
  pausedMs = 0
  constructor(page: Page, name: string) {
    this.page = page
    this.name = name
    this.dir = path.join(root, 'capture/out', name + '.frames')
  }
  async attach(page: Page) {
    this.cdp = await page.context().newCDPSession(page)
    this.cdp.on('Page.screencastFrame', async (f: any) => {
      if (this.base == null) this.base = f.metadata.timestamp
      const raw = f.metadata.timestamp - (this.base as number)
      this.cdp.send('Page.screencastFrameAck', { sessionId: f.sessionId }).catch(() => {})
      if (this.paused) {
        this.lastRaw = raw
        return
      }
      if (this.resumeFlag) {
        this.shift += raw - (this.lastRaw ?? raw) - 0.04
        this.resumeFlag = false
      }
      const t = Math.max(raw - this.shift, this.lastOut + 0.001)
      this.lastRaw = raw
      this.lastOut = t
      const file = path.join(this.dir, String(this.frames.length).padStart(6, '0') + '.jpg')
      fs.writeFileSync(file, Buffer.from(f.data, 'base64'))
      this.frames.push({ file, t })
    })
    const v = cfg.viewport
    await this.cdp.send('Page.startScreencast', { format: 'jpeg', quality: 92, maxWidth: Math.round(v.width * v.deviceScaleFactor), maxHeight: Math.round(v.height * v.deviceScaleFactor), everyNthFrame: 1 })
  }
  async start() {
    fs.rmSync(this.dir, { recursive: true, force: true })
    fs.mkdirSync(this.dir, { recursive: true })
    await this.attach(this.page)
    this.t0 = Date.now()
    return this
  }
  /** Switch the recording to another page (another browser context) mid-scene: staff screen, then the hospital's. Call while paused. */
  async follow(page: Page) {
    await this.cdp.send('Page.stopScreencast').catch(() => {})
    this.page = page
    await this.attach(page)
  }
  pause() {
    this.paused = true
    this.pAt = Date.now()
  }
  resume() {
    this.paused = false
    this.resumeFlag = true
    this.pausedMs += Date.now() - this.pAt
  }
  elapsed() {
    return (Date.now() - this.t0 - this.pausedMs - (this.paused ? Date.now() - this.pAt : 0)) / 1000
  }
  /** Run fn with recording paused (page loads, anything the viewer should not wait through). */
  async hidden<T>(fn: () => Promise<T>): Promise<T> {
    this.pause()
    try {
      return await fn()
    } finally {
      await sleep(250)
      this.resume()
    }
  }
  async stop(tailSeconds = cfg.tailHoldSeconds) {
    await sleep(400)
    await this.cdp.send('Page.stopScreencast').catch(() => {})
    if (!this.frames.length) throw new Error('no frames recorded for ' + this.name)
    const list: string[] = []
    const last = this.frames[this.frames.length - 1]
    tailSeconds = Math.max(tailSeconds, this.elapsed() - last.t + tailSeconds)
    this.frames.forEach((f, i) => {
      const next = this.frames[i + 1]
      const d = next ? next.t - f.t : tailSeconds
      list.push(`file '${f.file.replace(/\\/g, '/')}'`, `duration ${Math.max(d, 0.001).toFixed(4)}`)
    })
    list.push(`file '${last.file.replace(/\\/g, '/')}'`)
    const listFile = path.join(this.dir, 'list.txt')
    fs.writeFileSync(listFile, list.join('\n'))
    const out = path.join(root, 'capture/out', this.name + '.mp4')
    const r = spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', listFile, '-vf', `fps=${cfg.fps},scale=1920:1080:flags=lanczos,format=yuv420p`, '-c:v', 'libx264', '-crf', '17', '-preset', 'medium', '-movflags', '+faststart', out], { encoding: 'utf8' })
    if (r.status !== 0) throw new Error('ffmpeg: ' + (r.stderr || r.error))
    const dur = last.t + tailSeconds
    fs.rmSync(this.dir, { recursive: true, force: true })
    return { out, seconds: +dur.toFixed(2) }
  }
}

// ---- interaction helpers ------------------------------------------------------
let mx = 700
let my = 400
export async function glide(page: Page, x: number, y: number, steps = 28, ms = 14) {
  const sx = mx
  const sy = my
  for (let i = 1; i <= steps; i++) {
    const t = i / steps
    const e = t < 0.5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2
    await page.mouse.move(sx + (x - sx) * e, sy + (y - sy) * e)
    await sleep(ms)
  }
  mx = x
  my = y
}
export async function center(loc: Locator) {
  await loc.first().scrollIntoViewIfNeeded().catch(() => {})
  const b = await loc.first().boundingBox()
  if (!b) throw new Error('no bounding box')
  return { x: b.x + b.width / 2, y: b.y + b.height / 2 }
}
export async function moveTo(page: Page, loc: Locator) {
  const c = await center(loc)
  await glide(page, c.x, c.y)
  return c
}
export async function clickOn(page: Page, loc: Locator, { wait = 500 } = {}) {
  await moveTo(page, loc)
  await sleep(180)
  await page.mouse.down()
  await sleep(70)
  await page.mouse.up()
  await sleep(wait)
}
/** Types like a person, at a readable speed, after clicking into the field. */
export async function typeInto(page: Page, loc: Locator, text: string, delay = 38) {
  await clickOn(page, loc, { wait: 150 })
  await page.keyboard.type(text, { delay })
  await sleep(250)
}
export async function pick(page: Page, loc: Locator, option: string | { label: string }) {
  await moveTo(page, loc)
  await sleep(200)
  await loc.selectOption(option)
  await sleep(500)
}
export async function settle(page: Page, ms = 700) {
  await page.waitForLoadState('networkidle').catch(() => {})
  await page.waitForFunction(() => !document.querySelector('[aria-busy="true"],.loading,.spinner'), null, { timeout: 8000 }).catch(() => {})
  await sleep(ms)
}
export async function go(page: Page, route: string) {
  await page.goto(BASE + route, { waitUntil: 'networkidle' })
  await settle(page)
}
export async function smoothScroll(page: Page, dy: number, steps = 30, ms = 22) {
  for (let i = 0; i < steps; i++) {
    await page.mouse.wheel(0, dy / steps)
    await sleep(ms)
  }
}
/** Fail the take if forbidden strings (password, host names, real company names) are on screen. */
export async function guard(page: Page) {
  const txt = (await page.evaluate(() => document.body.innerText)).toLowerCase()
  const hit = (cfg.guards.forbiddenText as string[]).find((s) => txt.includes(s.toLowerCase()))
  if (hit) throw new Error(`guard: "${hit}" is on screen at ${page.url()}`)
}
/** Wait with the recording running; used to pad a scene to its target duration. */
export async function until(rec: Rec, seconds: number) {
  while (rec.elapsed() < seconds) await sleep(100)
  rec.lastOut = Math.max(rec.lastOut, seconds)
}

/**
 * Builds a packet for Dana Reyes through the real form. Used recorded (scene s12) and unrecorded (the scenes that need an
 * existing packet). Returns the link the form shows once.
 */
export async function buildPacket(page: Page, { human = false } = {}) {
  const title = 'Dana Reyes: credentials'
  const note = 'Riverside Medical Center, credentialing office'
  const boxes = page.getByRole('group', { name: 'Credentials to include' }).getByRole('checkbox')
  if (human) {
    await clickOn(page, boxes.nth(0), { wait: 250 })
    await clickOn(page, boxes.nth(1), { wait: 250 })
    await typeInto(page, page.getByLabel('Title'), title)
    await typeInto(page, page.getByLabel('Who is it for?'), note)
    await clickOn(page, page.getByRole('button', { name: 'Create packet link' }), { wait: 700 })
  } else {
    await boxes.nth(0).check()
    await boxes.nth(1).check()
    await page.getByLabel('Title').fill(title)
    await page.getByLabel('Who is it for?').fill(note)
    await page.getByRole('button', { name: 'Create packet link' }).click()
  }
  const box = page.getByLabel('Packet link')
  await box.waitFor()
  return await box.inputValue()
}
