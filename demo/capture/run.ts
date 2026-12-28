// usage: npx tsx capture/run.ts [s2 s6 ...]     (no ids = every scene in order)
//        npx tsx capture/run.ts --rebuild       (force a fresh website build first)
import fs from 'node:fs'
import path from 'node:path'
import { buildSite, cfg, guard, launch, newSession, Rec, root, serveSite, until, World } from './lib'
import { scenes } from './scenes'

const args = process.argv.slice(2)
const rebuild = args.includes('--rebuild')
const want = args.filter((a) => !a.startsWith('--'))
const ids = want.length ? want : Object.keys(scenes)

fs.mkdirSync(path.join(root, 'capture/out'), { recursive: true })
buildSite(rebuild)
const server = await serveSite()
const browser = await launch()
const extra: { close: () => Promise<void> }[] = []
let failed = 0

for (const id of ids) {
  const sc = scenes[id]
  if (!sc) { console.log('skip', id, '(title cards are drawn by Remotion, or no such scene)'); continue }
  const world = new World()
  const session = await newSession(browser, { seat: sc.seat, world })
  const hospital = async () => {
    const h = await newSession(browser, { world }) // signed out, same world: the hospital's browser
    extra.push(h.context)
    return h
  }
  const { page } = session
  const rec = new Rec(page, id)
  try {
    await sc.prep?.({ page, session, hospital }) // loads the page; no frames yet
    await rec.start()
    await page.mouse.move(700, 420) // forces a first frame
    await sc.run({ page, rec, session, hospital })
    await guard(rec.page)
    await until(rec, sc.secs)
    const r = await rec.stop()
    fs.writeFileSync(path.join(root, 'capture/out', id + '.json'), JSON.stringify({ id, seconds: r.seconds, target: sc.secs }))
    console.log('OK  ', id, r.seconds + 's', '(target', sc.secs + 's)')
  } catch (e: any) {
    failed++
    console.log('FAIL', id, String(e.message || e).split('\n')[0])
    await rec.page.screenshot({ path: path.join(root, 'capture/out', id + '.fail.png') }).catch(() => {})
  } finally {
    await session.context.close()
    for (const c of extra.splice(0)) await c.close().catch(() => {})
  }
}
await browser.close()
server.close()
process.exit(failed ? 1 : 0)
