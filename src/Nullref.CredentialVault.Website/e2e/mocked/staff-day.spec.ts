import { expect, test } from '@playwright/test'
import { signIn, signInAsAdmin } from './helpers'
import { installApi, World } from './world'

/**
 * One credentialer's working day, start to finish, in a real browser: sign in, see what needs attention, check a credential,
 * share a packet with a hospital, and withdraw it. The hospital is a second, signed-out browser context.
 */
test('a credentialer verifies a credential and shares a packet that a hospital can open, then withdraw', async ({ browser }) => {
  const world = new World()
  const staffContext = await browser.newContext()
  await installApi(staffContext, world)
  const page = await staffContext.newPage()

  // A wrong password says so, once, and stays on the page.
  await signIn(page, 'admin@test.com', 'not-the-password')
  await expect(page.getByRole('alert')).toContainText('do not match')
  await expect(page).toHaveURL(/\/login/)

  // The right one lands on the dashboard with the day's figures.
  await signInAsAdmin(page)
  await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
  await expect(page.getByRole('link', { name: /Waiting for verification/ })).toContainText('2')
  await expect(page.getByRole('link', { name: /Exclusion hits/ })).toContainText('1')

  // Work the queue: an unverified California license for Omar Haddad.
  await page.getByRole('link', { name: 'Verification queue' }).click()
  await expect(page.getByRole('heading', { name: 'Verification queue' })).toBeVisible()
  const omarRow = page.getByRole('row', { name: /Omar Haddad/ })
  await omarRow.getByRole('button', { name: 'Verify' }).click()
  const dialog = page.getByRole('dialog')
  await expect(dialog.getByText('No checks recorded yet.')).toBeVisible()

  // Verified is refused without evidence; a failed lookup needs none.
  await dialog.getByLabel('Result').selectOption('Verified')
  await expect(dialog.getByRole('button', { name: 'Record result' })).toBeDisabled()
  await dialog.getByLabel('Evidence file (required)').selectOption({ label: 'tx-board-lookup.png' })
  await dialog.getByLabel('Notes').fill('Board website lists the license as active through March 2027.')
  await dialog.getByRole('button', { name: 'Record result' }).click()
  await expect(dialog.getByText('Recorded.')).toBeVisible()
  await expect(dialog.getByText('Board website lists the license as active through March 2027.')).toBeVisible()
  await dialog.getByRole('button', { name: 'Close' }).first().click()
  await expect(page.getByRole('row', { name: /Omar Haddad/ })).toHaveCount(0)

  // Find Dana, open her record, and read her credentials.
  await page.getByRole('link', { name: 'Clinicians' }).click()
  await page.getByPlaceholder('Name, NPI or email').fill('reyes')
  await expect(page.getByRole('link', { name: 'Dana Reyes' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Omar Haddad' })).toHaveCount(0)
  await page.getByRole('link', { name: 'Dana Reyes' }).click()
  await expect(page.getByRole('heading', { name: 'Dana Reyes' })).toBeVisible()
  await expect(page.locator('tbody.grouped').filter({ hasText: /Florida/ })).toContainText('Expired')

  // Build a packet with the two sound credentials; the expired one is not on offer.
  await page.getByRole('tab', { name: 'Packets' }).click()
  await page.getByRole('link', { name: 'Build a packet' }).click()
  await expect(page.getByRole('heading', { name: 'Build a packet' })).toBeVisible()
  const choices = page.getByRole('group', { name: 'Credentials to include' }).getByRole('checkbox')
  await expect(choices).toHaveCount(2)
  await choices.nth(0).check()
  await choices.nth(1).check()
  await page.getByLabel('Title').fill('Medical staff office review')
  await page.getByLabel('Who is it for?').fill('Mercy General credentialing office')
  await page.getByRole('button', { name: 'Create packet link' }).click()
  const link = await page.getByLabel('Packet link').inputValue()
  expect(link).toMatch(/\/p\/tok/)

  // The hospital opens it with no account.
  const hospital = await browser.newContext()
  await installApi(hospital, world)
  const guest = await hospital.newPage()
  await guest.goto(link)
  await expect(guest.getByRole('heading', { name: 'Medical staff office review' })).toBeVisible()
  await expect(guest.getByText('Credential packet for Dana Reyes')).toBeVisible()
  await expect(guest.getByText('All 2 verified, 1 expiring soon')).toBeVisible()
  await expect(guest.getByRole('row', { name: /RN-884213/ })).toContainText('Verified')
  await expect(guest.getByText('Mercy General credentialing office')).toBeVisible()

  // Withdraw it; the same link now says it cannot be opened.
  await page.getByRole('button', { name: 'Revoke' }).first().click()
  await page.getByRole('dialog').getByRole('button', { name: 'Revoke link' }).click()
  await guest.reload()
  await expect(guest.getByRole('heading', { name: 'This link cannot be opened' })).toBeVisible()

  await hospital.close()
  await staffContext.close()
})

test('alerts can be acknowledged and then filtered back in', async ({ browser }) => {
  const world = new World()
  const context = await browser.newContext()
  await installApi(context, world)
  const page = await context.newPage()
  await signInAsAdmin(page)

  await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Alerts' }).click()
  await expect(page.getByRole('row')).toHaveCount(4) // header plus three alerts
  await page.getByRole('row', { name: /Expired/ }).getByRole('button', { name: 'Acknowledge' }).click()
  await expect(page.getByRole('row')).toHaveCount(3)
  await page.getByLabel('Show acknowledged').check()
  await expect(page.getByRole('row')).toHaveCount(4)
  await context.close()
})

test('evidence files reach the hospital only when the packet allows them, and each download is logged', async ({ browser }) => {
  const world = new World()
  const staffContext = await browser.newContext()
  await installApi(staffContext, world)
  const page = await staffContext.newPage()
  await signInAsAdmin(page)
  const hospital = await browser.newContext()
  await installApi(hospital, world)
  const guest = await hospital.newPage()

  async function buildPacket(title: string, withEvidence: boolean) {
    await page.goto('/staff/packets?clinician=c-dana')
    await page.getByRole('group', { name: 'Credentials to include' }).getByRole('checkbox').nth(0).check()
    await page.getByLabel('Title').fill(title)
    if (withEvidence) await page.getByLabel(/download the evidence files/).check()
    await page.getByRole('button', { name: 'Create packet link' }).click()
    return page.getByLabel('Packet link').inputValue()
  }

  // Default: status only, no files and no evidence column.
  await guest.goto(await buildPacket('Status only', false))
  await expect(guest.getByRole('heading', { name: 'Status only' })).toBeVisible()
  await expect(guest.getByRole('columnheader', { name: 'Evidence files' })).toHaveCount(0)
  await expect(guest.getByRole('link', { name: /tx-board-lookup/ })).toHaveCount(0)

  // Opted in: the file is listed and downloads.
  await guest.goto(await buildPacket('With evidence', true))
  await expect(guest.getByRole('heading', { name: 'With evidence' })).toBeVisible()
  const href = await guest.getByRole('link', { name: /tx-board-lookup\.png/ }).getAttribute('href')
  expect(href).toMatch(/\/api\/v1\/packet\/tok\w+\/document\/d-1$/)
  // Browsers do not route a download click through the mock, so make the same request from the page.
  const status = await guest.evaluate(async (url) => (await fetch(url!)).status, href)
  expect(status).toBe(200)

  // Staff see the download in that packet's access log, separate from the page view.
  await page.goto('/staff/packets?clinician=c-dana')
  await expect(page.getByText('Evidence files shared')).toBeVisible()
  await page.getByRole('row', { name: /With evidence/ }).getByRole('button', { name: 'Access log' }).click()
  await expect(page.getByText(/Downloaded tx-board-lookup\.png/)).toBeVisible()
  await expect(page.getByText(/Viewed/)).toBeVisible()

  await hospital.close()
  await staffContext.close()
})
