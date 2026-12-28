import { expect, test } from '@playwright/test'
import { signIn } from './helpers'
import { installApi, World } from './world'

/**
 * Not an assertion suite: it photographs the main screens (light and dark, desktop and phone width) into
 * e2e-screens/ so a design change can be looked at. The folder is gitignored.
 */
const OUT = 'e2e-screens'

for (const theme of ['light', 'dark'] as const) {
  test(`screens: ${theme}`, async ({ browser }) => {
    const world = new World()
    const context = await browser.newContext({ viewport: { width: 1360, height: 860 }, colorScheme: theme })
    await installApi(context, world)
    await context.addInitScript((t) => { try { localStorage.setItem('credentialvault:theme', t) } catch { /* ignore */ } }, theme)
    const page = await context.newPage()
    const shot = (name: string) => page.screenshot({ path: `${OUT}/${theme}-${name}.png`, fullPage: true })

    await page.goto('/login')
    await page.getByLabel('Email').waitFor()
    await shot('login')

    await signIn(page, 'admin@test.com')
    await page.getByRole('heading', { name: 'Dashboard' }).waitFor()
    await page.getByText('Latest alerts').waitFor()
    await shot('dashboard')

    await page.goto('/staff/clinicians')
    await page.getByRole('link', { name: 'Dana Reyes' }).waitFor()
    await shot('clinicians')

    await page.getByRole('link', { name: 'Dana Reyes' }).click()
    await page.getByRole('heading', { name: 'Dana Reyes' }).waitFor()
    await page.getByRole('row', { name: /Florida/ }).waitFor()
    await shot('clinician')

    await page.getByRole('button', { name: 'Verify' }).first().click()
    await page.getByRole('dialog').waitFor()
    await shot('verify-dialog')
    await page.keyboard.press('Escape')

    await page.goto('/staff/verification')
    await page.getByRole('row', { name: /Omar/ }).waitFor()
    await shot('queue')

    await page.goto('/staff/seats')
    await expect(page.getByRole('heading', { name: 'Staff' })).toBeVisible()
    await shot('staff')
    await page.goto('/staff/packets?clinician=c-dana')
    await page.getByRole('heading', { name: 'Build a packet' }).waitFor()
    await page.getByRole('checkbox').first().check()
    await page.getByLabel('Title').fill('Medical staff office review')
    await page.getByRole('button', { name: 'Create packet link' }).click()
    const link = await page.getByLabel('Packet link').inputValue()
    await shot('packet-builder')

    const guest = await browser.newContext({ viewport: { width: 1100, height: 800 }, colorScheme: theme })
    await installApi(guest, world)
    await guest.addInitScript((t) => { try { localStorage.setItem('credentialvault:theme', t) } catch { /* ignore */ } }, theme)
    const open = await guest.newPage()
    await open.goto(link)
    await open.getByRole('heading', { name: 'Medical staff office review' }).waitFor()
    await open.screenshot({ path: `${OUT}/${theme}-packet.png`, fullPage: true })
    await guest.close()

    const phone = await browser.newContext({ viewport: { width: 390, height: 800 }, colorScheme: theme })
    await installApi(phone, world)
    await phone.addInitScript((t) => { try { localStorage.setItem('credentialvault:theme', t) } catch { /* ignore */ } }, theme)
    const small = await phone.newPage()
    await signIn(small, 'admin@test.com')
    await small.getByRole('heading', { name: 'Dashboard' }).waitFor()
    await small.getByText('Latest alerts').waitFor()
    await small.screenshot({ path: `${OUT}/${theme}-phone-dashboard.png`, fullPage: true })
    await small.goto('/staff/clinicians/c-dana')
    await small.getByRole('row', { name: /Florida/ }).waitFor()
    await small.screenshot({ path: `${OUT}/${theme}-phone-clinician.png`, fullPage: true })
    await phone.close()
    await context.close()
  })
}
