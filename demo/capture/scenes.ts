import type { Page } from 'playwright-core'
import { addLakeviewStory } from '../../src/Nullref.CredentialVault.Website/e2e/mocked/fixtures'
import { badge, buildPacket, clickOn, glide, go, moveTo, pick, settle, sleep, smoothScroll, typeInto, type Rec, type Seat, type Session } from './lib'

/**
 * One entry per scene. `seat` signs the scene in as that role (no password on camera). `prep` loads the page before recording
 * starts (no frames); `run` is what the viewer sees. `secs` is the target length the take is padded to.
 * Names (Dana Reyes, Omar Haddad, Ines Albrecht) come from the stand-in API in e2e/mocked/world.ts; they are invented.
 */
export interface Ctx {
  page: Page
  rec: Rec
  session: Session
  /** Opens a second, signed-out browser context on the same world (the hospital's browser). */
  hospital: () => Promise<Session>
}
export interface Scene {
  seat?: Seat
  secs: number
  prep?: (c: Omit<Ctx, 'rec'>) => Promise<void>
  run: (c: Ctx) => Promise<void>
}

export const scenes: Record<string, Scene> = {
  // s1 and s17 are title cards drawn by Remotion; there is nothing to capture.

  s2: {
    secs: 9,
    prep: async ({ page }) => { await go(page, '/') },
    run: async ({ page }) => {
      await glide(page, 520, 330); await sleep(1200)
      await glide(page, 1030, 380, 30); await sleep(1500) // the sample packet card
      await page.evaluate(() => document.querySelector('#problem')?.scrollIntoView({ behavior: 'smooth' }))
      await sleep(2600)
      await glide(page, 700, 520, 24); await sleep(1500)
    },
  },
  s3: {
    secs: 8,
    prep: async ({ page }) => { await go(page, '/'); await page.evaluate(() => document.querySelector('#how')?.scrollIntoView()); await sleep(600) },
    run: async ({ page }) => {
      await glide(page, 420, 360); await sleep(1500)
      await glide(page, 900, 360, 34); await sleep(1500)
      await smoothScroll(page, 340); await sleep(1800)
    },
  },
  s4: {
    secs: 8,
    prep: async ({ page }) => { await go(page, '/login') },
    run: async ({ page }) => {
      for (const n of ['Credentialer', 'Recruiter', 'Viewer', 'Clinician']) {
        await moveTo(page, page.getByRole('button', { name: n, exact: true })); await sleep(550)
      }
      await clickOn(page, page.getByRole('button', { name: /Start the demo as Admin/ }), { wait: 600 })
      await page.waitForURL(/\/staff$/, { timeout: 8000 }).catch(() => {})
      await settle(page, 1200)
    },
  },
  s5: {
    seat: 'admin', secs: 9,
    prep: async ({ page }) => { await go(page, '/staff') },
    run: async ({ page }) => {
      await glide(page, 420, 190); await sleep(700)
      await glide(page, 1250, 190, 40); await sleep(900)
      await moveTo(page, badge(page, 'Exclusion hit')); await sleep(1400)
      await moveTo(page, page.getByRole('link', { name: 'Dana Reyes' }).last()); await sleep(1800)
    },
  },
  s6: {
    seat: 'admin', secs: 7,
    prep: async ({ page }) => { await go(page, '/staff/clinicians') },
    run: async ({ page }) => {
      await typeInto(page, page.getByPlaceholder('Name, NPI or email'), 'Reyes')
      await settle(page, 900)
      await moveTo(page, page.getByRole('link', { name: 'Dana Reyes' })); await sleep(1200)
    },
  },
  s7: {
    seat: 'admin', secs: 10,
    prep: async ({ page }) => { await go(page, '/staff/clinicians/c-dana') },
    run: async ({ page }) => {
      await glide(page, 600, 130); await sleep(900)
      for (const s of ['Verified', 'Expiring', 'Expired']) {
        await moveTo(page, badge(page, s)); await sleep(1100)
      }
      await clickOn(page, page.getByRole('tab', { name: 'Documents' }), { wait: 1800 })
    },
  },
  s8: {
    seat: 'admin', secs: 12,
    prep: async ({ page }) => { await go(page, '/staff/verification') },
    run: async ({ page }) => {
      await clickOn(page, page.getByRole('row', { name: /Omar Haddad/ }).getByRole('button', { name: 'Verify' }), { wait: 1200 })
      const dlg = page.getByRole('dialog')
      const auto = dlg.getByRole('button', { name: 'Try the automatic check' })
      if (await auto.isVisible().catch(() => false)) { await clickOn(page, auto, { wait: 1300 }) }
      await pick(page, dlg.getByLabel('Result'), { label: 'Verified' })
      const ev = dlg.getByLabel(/Evidence file/)
      await pick(page, ev, { label: await ev.locator('option').nth(1).innerText() })
      await typeInto(page, dlg.getByLabel('Notes'), 'Found on the board lookup. Screenshot attached.')
      await clickOn(page, dlg.getByRole('button', { name: 'Record result' }), { wait: 1600 })
    },
  },
  s9: {
    seat: 'admin', secs: 9,
    prep: async ({ page }) => { await go(page, '/staff/clinicians/c-ines') },
    run: async ({ page }) => {
      await glide(page, 600, 130); await sleep(700)
      await clickOn(page, page.getByRole('tab', { name: 'Exclusion checks' }), { wait: 1200 })
      await moveTo(page, page.getByText(/No NPI on file/)); await sleep(1600)
      await moveTo(page, badge(page, 'Listed')); await sleep(1800)
    },
  },
  s10: {
    seat: 'admin', secs: 9,
    prep: async ({ page }) => { await go(page, '/staff/alerts') },
    run: async ({ page }) => {
      await glide(page, 700, 330); await sleep(900)
      await moveTo(page, badge(page, 'Exclusion hit')); await sleep(1200)
      await moveTo(page, badge(page, /Expires in 30 days/)); await sleep(1200)
      await clickOn(page, page.getByRole('button', { name: 'Acknowledge' }).first(), { wait: 1800 })
    },
  },
  s11: {
    seat: 'admin', secs: 8,
    prep: async ({ page }) => { await go(page, '/staff/clinicians/c-dana?tab=references') },
    run: async ({ page }) => {
      await glide(page, 620, 330); await sleep(1200)
      await moveTo(page, page.getByText('Dr. Helen Park').first()); await sleep(1600)
      await smoothScroll(page, 220); await sleep(1500)
    },
  },
  s12: {
    seat: 'admin', secs: 12,
    prep: async ({ page }) => { await go(page, '/staff/packets?clinician=c-dana') },
    run: async ({ page }) => {
      await buildPacket(page, { human: true })
      await moveTo(page, page.getByLabel('Packet link')); await sleep(2200)
    },
  },
  s13: {
    seat: 'admin', secs: 10,
    prep: async ({ page }) => { /* the packet is built in run(), hidden, then opened in the hospital's own browser context */ void page },
    run: async ({ rec, page, hospital }) => {
      // Everything up to the hospital's first view happens off camera; the recording then follows the hospital's own browser.
      const h = await rec.hidden(async () => {
        await go(page, '/staff/packets?clinician=c-dana')
        const link = await buildPacket(page)
        const hs = await hospital()
        await hs.page.goto(link, { waitUntil: 'networkidle' })
        await settle(hs.page, 600)
        await rec.follow(hs.page)
        return hs
      })
      await h.page.mouse.move(701, 301) // forces a first frame from the new page
      await glide(h.page, 700, 300); await sleep(1500)
      await smoothScroll(h.page, 260); await sleep(1800)
      await glide(h.page, 600, 520); await sleep(1200)
    },
  },
  s14: {
    seat: 'admin', secs: 10,
    prep: async ({ page }) => { void page },
    run: async ({ rec, page, hospital }) => {
      await rec.hidden(async () => {
        await go(page, '/staff/packets?clinician=c-dana')
        const link = await buildPacket(page)
        const h = await hospital()
        await h.page.goto(link, { waitUntil: 'networkidle' })
        await h.page.reload({ waitUntil: 'networkidle' }) // two views for the log
        await go(page, '/staff/clinicians/c-dana?tab=packets')
        ;(page as any).__link = link
      })
      await clickOn(page, page.getByRole('button', { name: 'Access log' }), { wait: 1800 })
      await clickOn(page, page.getByRole('button', { name: 'Revoke' }), { wait: 1000 })
      await clickOn(page, page.getByRole('dialog').getByRole('button', { name: 'Revoke link' }), { wait: 1400 })
      await rec.hidden(async () => { await page.goto((page as any).__link, { waitUntil: 'networkidle' }) })
      await page.mouse.move(702, 422) // forces a first frame of the "cannot be opened" page
      await sleep(2200)
    },
  },
  s15: {
    seat: 'clinician', secs: 9,
    prep: async ({ page }) => { await go(page, '/me') },
    run: async ({ page }) => {
      await glide(page, 700, 150); await sleep(900)
      await moveTo(page, page.getByText(/expires in 19 days/i).first()); await sleep(1500)
      await moveTo(page, page.getByText(/Upload the renewed document/).first()); await sleep(1500)
      await moveTo(page, page.getByRole('button', { name: 'Upload a file' })); await sleep(1200)
    },
  },
  s16: {
    seat: 'admin', secs: 8,
    prep: async ({ page }) => { await go(page, '/staff/seats') },
    run: async ({ page }) => {
      await glide(page, 700, 150); await sleep(800)
      await moveTo(page, page.getByRole('row', { name: /Casey Credentialer/ }).getByRole('cell').nth(1)); await sleep(1300)
      await clickOn(page, page.getByRole('row', { name: /Casey Credentialer/ }).getByRole('button', { name: 'New setup link' }), { wait: 1600 })
    },
  },

  // Scenes added for the expansion (plan K5). Same invented people; Lakeview Regional is a fictional facility.
  s5b: {
    seat: 'executive', secs: 11,
    prep: async ({ page }) => { await go(page, '/staff/insights') },
    run: async ({ page }) => {
      await glide(page, 420, 240); await sleep(900)
      await moveTo(page, page.getByRole('link', { name: /Ready to work/ })); await sleep(1400)
      await moveTo(page, page.getByRole('link', { name: /Median time to clear/ })); await sleep(1400)
      await smoothScroll(page, 420); await sleep(1500)
      await moveTo(page, page.getByRole('row', { name: /Dana Reyes/ })); await sleep(1800)
    },
  },
  s6b: {
    seat: 'recruiter', secs: 12,
    prep: async ({ page, session }) => { addLakeviewStory(session.scenario, session.world); await go(page, '/staff/assignments/as-lake') },
    run: async ({ page }) => {
      await glide(page, 620, 200); await sleep(900)
      await moveTo(page, page.getByRole('row', { name: /ACLS/ })); await sleep(1500)
      await moveTo(page, page.getByRole('row', { name: /Tb Test/i })); await sleep(1500)
      await clickOn(page, page.getByRole('button', { name: 'Request missing items' }), { wait: 1800 })
      await moveTo(page, page.getByText(/sent to dana\.reyes@example\.com/i)); await sleep(1500)
    },
  },
  s10b: {
    seat: 'recruiter', secs: 10,
    prep: async ({ page }) => { await go(page, '/staff/clinicians/c-dana?tab=messages') },
    run: async ({ page }) => {
      await clickOn(page, page.getByRole('button', { name: 'Send a message' }), { wait: 900 })
      const dlg = page.getByRole('dialog')
      await dlg.getByLabel('A message I write').check()
      await typeInto(page, dlg.getByLabel('Subject'), 'Checking in')
      await typeInto(page, dlg.getByRole('textbox', { name: 'Message' }), 'Please upload your renewed ACLS card.')
      await clickOn(page, dlg.getByRole('button', { name: /^Send/ }), { wait: 1400 })
      await moveTo(page, page.getByRole('row', { name: /Checking in/ })); await sleep(1800)
    },
  },
  s12b: {
    seat: 'clinician', secs: 10,
    prep: async ({ page }) => { await go(page, '/me') },
    run: async ({ page }) => {
      await glide(page, 700, 160); await sleep(800)
      await clickOn(page, page.getByRole('button', { name: 'Read and sign' }).first(), { wait: 1200 })
      const dlg = page.getByRole('dialog')
      await typeInto(page, dlg.getByLabel('Type your full name to sign'), 'Dana Reyes')
      await clickOn(page, dlg.getByRole('checkbox'), { wait: 700 })
      await clickOn(page, dlg.getByRole('button', { name: 'Sign', exact: true }), { wait: 1600 })
    },
  },
  s14b: {
    seat: 'credentialer', secs: 10,
    prep: async ({ page }) => { await go(page, '/staff/clinicians/c-dana') },
    run: async ({ page }) => {
      await clickOn(page, page.getByRole('button', { name: 'Audit file' }), { wait: 1400 })
      const dlg = page.getByRole('dialog', { name: 'Audit file' })
      await moveTo(page, dlg.getByRole('row', { name: /State License/i }).first()); await sleep(1400)
      await moveTo(page, dlg.getByLabel('As of')); await dlg.getByLabel('As of').fill('2026-10-14')
      await settle(page, 1400)
      await moveTo(page, dlg.getByRole('button', { name: 'Download PDF' })); await sleep(1400)
    },
  },
  s15b: {
    seat: 'admin', secs: 10,
    prep: async ({ page }) => { await go(page, '/staff/insights/roi') },
    run: async ({ page }) => {
      await glide(page, 620, 220); await sleep(1200)
      await smoothScroll(page, 360); await sleep(1800)
      await glide(page, 900, 480, 30); await sleep(1800)
    },
  },
  // Scenes added after the expansion shipped (Reports, Health and screening, Integrations). Same invented people.
  s9b: {
    seat: 'credentialer', secs: 14,
    prep: async ({ page }) => { await go(page, '/staff/clinicians/c-dana?tab=health') },
    run: async ({ page }) => {
      await glide(page, 640, 220); await sleep(1100)
      await clickOn(page, page.getByRole('button', { name: 'Order background check' }), { wait: 1200 })
      await clickOn(page, page.getByLabel(/signed disclosure and authorization/), { wait: 900 })
      await clickOn(page, page.getByRole('button', { name: 'Place order' }), { wait: 1500 })
      await moveTo(page, page.getByRole('list', { name: 'Background check progress' })); await sleep(2200)
    },
  },
  s14c: {
    seat: 'credentialer', secs: 11,
    prep: async ({ page }) => { await go(page, '/staff/reports') },
    run: async ({ page }) => {
      await glide(page, 620, 200); await sleep(1100)
      const asOf = page.getByRole('region', { name: 'Credential compliance' }).getByLabel('As of')
      await moveTo(page, asOf); await asOf.fill('2026-10-17'); await sleep(900) // the stand-in's world is frozen at 24 Oct 2026
      const card = page.getByRole('region', { name: 'Expirations' })
      await pick(page, card.getByLabel('Within the next'), { label: '180 days' })
      await clickOn(page, card.getByRole('button', { name: 'Download CSV' }), { wait: 1600 })
      await moveTo(page, page.getByRole('region', { name: 'Credential compliance' }).getByRole('button', { name: 'Download PDF' })); await sleep(1800)
    },
  },
  s16b: {
    seat: 'admin', secs: 11,
    prep: async ({ page }) => { await go(page, '/staff/integrations') },
    run: async ({ page }) => {
      await glide(page, 640, 200); await sleep(1200)
      await smoothScroll(page, 260); await sleep(1400)
      await clickOn(page, page.getByRole('button', { name: 'Push now' }), { wait: 1800 })
      await moveTo(page, page.getByRole('status')); await sleep(1600)
    },
  },

  // Scenes for features the first cut left out: vendor management system, Nursys and the compact, document pre-fill.
  s6c: {
    seat: 'admin', secs: 14,
    prep: async ({ page, session }) => {
      addLakeviewStory(session.scenario, session.world)
      // A second Lakeview assignment whose requirement set asks for nothing, so it is Ready and can be submitted (see vms.spec.ts).
      session.scenario.requirementSets.push({ requirementSetId: 'rs-lake-open', facilityId: 'f-3', facilityName: 'Lakeview Regional', name: 'Lakeview Regional, general', profession: null, unit: null, isActive: true, isLibrary: false, items: [] } as never)
      session.scenario.assignments.push({ assignmentId: 'as-lake-ready', clinicianId: 'c-dana', facilityId: 'f-3', requirementSetId: 'rs-lake-open', unit: null, startDate: '2027-02-15', endDate: '2027-05-15', status: 'Pending', billRateHourly: null, hoursPerWeek: null } as never)
      await go(page, '/staff/assignments/as-lake-ready')
    },
    run: async ({ page, rec }) => {
      const asks = page.getByText('The facility asks for a TB questionnaire signed this year.')
      await glide(page, 620, 200); await sleep(800)
      await moveTo(page, page.getByRole('heading', { level: 2, name: 'Vendor management system' })); await sleep(1100)
      await clickOn(page, page.getByRole('button', { name: 'Submit to VMS' }), { wait: 1400 })
      await moveTo(page, page.getByText('Submitted').first()); await sleep(1200)
      // The stand-in answers on its own clock; the wait is not filmed.
      await rec.hidden(async () => { await asks.waitFor({ timeout: 25_000 }) })
      await page.mouse.move(702, 430) // forces a first frame after the pause
      await moveTo(page, asks); await sleep(2200)
    },
  },
  s8b: {
    seat: 'credentialer', secs: 16,
    prep: async ({ page, session }) => {
      addLakeviewStory(session.scenario, session.world)
      session.scenario.automatic = { requiresManual: false, message: 'Checked through Nursys.' } as never
      await go(page, '/staff/clinicians/c-dana')
    },
    run: async ({ page, rec }) => {
      const license = page.locator('tbody.grouped').filter({ hasText: /RN-884213/ })
      await glide(page, 600, 150); await sleep(700)
      await moveTo(page, license.getByText('Checked through Nursys')); await sleep(1300)
      await moveTo(page, license.getByText(/Multistate \(compact\)/)); await sleep(1500)
      await clickOn(page, license.getByRole('button', { name: 'Verify' }), { wait: 1200 })
      const dlg = page.getByRole('dialog')
      await clickOn(page, dlg.getByRole('button', { name: 'Check Nursys' }), { wait: 1800 })
      // Then the facility's checklist: the Texas compact license meets the Florida requirement line.
      await rec.hidden(async () => { await go(page, '/staff/assignments/as-lake') })
      await page.mouse.move(702, 430)
      const note = page.getByText(/compact\) license from TX/)
      if (await note.count()) { await moveTo(page, note.first()); await sleep(2200) } else { await moveTo(page, page.getByRole('row', { name: /State License/i }).first()); await sleep(2200) }
    },
  },
  s15c: {
    seat: 'clinician', secs: 13,
    prep: async ({ page }) => { await go(page, '/me') },
    run: async ({ page }) => {
      await glide(page, 700, 160); await sleep(700)
      await moveTo(page, page.getByRole('button', { name: 'Upload a file' })); await sleep(700)
      await page.getByLabel('Choose a file to upload').setInputFiles({ name: 'license-TX-RN-123456-2027-08-31.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4 demo') })
      const panel = page.getByRole('dialog', { name: 'We read this from your document' })
      await panel.waitFor({ timeout: 8000 }); await sleep(1200)
      await moveTo(page, panel.getByLabel('Number')); await sleep(1100)
      await moveTo(page, panel.getByText('Check this: the reader was not sure').first()); await sleep(1400)
      await moveTo(page, panel.getByText('not yet verified')); await sleep(1200)
      await clickOn(page, panel.getByRole('button', { name: 'Looks right' }), { wait: 1600 })
    },
  },
}

