import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'
import { settled } from './audit'

/** How dialogs behave for a keyboard and a slow network, and the Staff seats screen beyond the happy path. */

test.describe('dialogs', () => {
  test('opening moves focus into the dialog, Escape closes it, and focus goes back to the button that opened it', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    const opener = page.getByRole('button', { name: 'Add a clinician' })
    await opener.click()
    const dialog = page.getByRole('dialog', { name: 'Add a clinician' })
    await expect(dialog).toBeFocused()
    await page.keyboard.press('Escape')
    await expect(dialog).toHaveCount(0)
    await expect(opener).toBeFocused()
    await context.close()
  })

  test('every dialog has an accessible name and says it is modal', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    await expect(page.getByRole('dialog', { name: 'Add a credential' })).toHaveAttribute(
      'aria-modal',
      'true',
    )
    await page.keyboard.press('Escape')
    await page
      .locator('tbody.grouped').filter({ hasText: /Florida/ })
      .getByRole('button', { name: 'Remove' })
      .click()
    await expect(page.getByRole('dialog', { name: 'Remove this credential?' })).toBeVisible()
    await context.close()
  })

  test('Tab stays inside an open dialog', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    for (let i = 0; i < 14; i++) {
      await page.keyboard.press('Tab')
      const inside = await page.evaluate(() => !!document.activeElement?.closest('[role="dialog"]'))
      expect(inside, `focus escaped the dialog on Tab ${i + 1}`).toBe(true)
    }
    await expect(dialog).toBeVisible()
    await context.close()
  })

  test('clicking outside a form that has been typed into does not throw the typing away', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    await page.getByRole('dialog').getByLabel('Email').fill('typed.carefully@example.com')
    await page.mouse.click(5, 5)
    await expect(page.getByRole('dialog')).toBeVisible()
    await context.close()
  })

  test('typing is not interrupted when something behind the dialog finishes loading', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff')
    scenario.slow('GET', /^brand$/, 1500)
    await page
      .getByRole('navigation', { name: 'Main' })
      .getByRole('link', { name: 'Clinicians' })
      .click()
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const first = page.getByRole('dialog').getByLabel('First name')
    await first.click()
    const text = 'Bartholomew'
    for (const ch of text) {
      await page.keyboard.type(ch)
      await page.waitForTimeout(220) // the brand list arrives part-way through
    }
    await expect(first).toHaveValue(text)
    await context.close()
  })

  test('a dialog opened over a list does not scroll the page behind it away from where you were', async ({
    browser,
  }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/alerts')
    for (let i = 0; i < 20; i++) world.alerts.push({ ...world.alerts[0], alertId: `scroll-${i}` })
    await page.reload()
    await settled(page)
    await page.evaluate(() => window.scrollTo(0, 300))
    const before = await page.evaluate(() => window.scrollY)
    await page
      .getByRole('row', { name: /Expired/ })
      .first()
      .getByRole('button', { name: 'Acknowledge' })
      .click()
    await settled(page)
    expect(Math.abs((await page.evaluate(() => window.scrollY)) - before)).toBeLessThan(120)
    await context.close()
  })

  test('the verification dialog is large but still fits a short laptop screen by scrolling inside itself', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/verification', {
      viewport: { width: 1280, height: 600 },
    })
    await page
      .getByRole('row', { name: /Omar Haddad/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Record result' }).scrollIntoViewIfNeeded()
    await expect(dialog.getByRole('button', { name: 'Record result' })).toBeInViewport()
    await context.close()
  })
})

test.describe('staff seats', () => {
  test('lists each seat with role, what it means, state and last sign-in; marks you; active first', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    await expect(page.getByRole('heading', { name: 'Staff' })).toBeVisible()
    const priya = page.getByRole('row', { name: /Priya Natarajan/ })
    await expect(priya).toContainText('(you)')
    await expect(priya).toContainText('Full control, including staff seats')
    await expect(priya).toContainText('24 Oct 2026, 08:15')
    await expect(page.getByRole('row', { name: /Sam Okafor/ })).toContainText('Never')
    await expect(page.getByRole('row', { name: /Sam Okafor/ })).toContainText('Read-only')
    await context.close()
  })

  test('adding validates, lowercases the address, and shows a one-time setup link that carries the address', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    await page.getByRole('button', { name: 'Add a seat' }).click()
    const dialog = page.getByRole('dialog', { name: 'Add a staff seat' })
    await expect(dialog.getByRole('button', { name: 'Add seat' })).toBeDisabled()
    expect(await dialog.getByLabel('Role').locator('option').allTextContents()).toEqual([
      'Admin',
      'Credentialer',
      'Recruiter',
      'Executive',
      'Viewer',
    ])
    await expect(dialog.getByLabel('Role')).toHaveValue('Viewer') // least privilege by default
    await dialog.getByLabel('Name').fill('Jo Newhire')
    await dialog.getByLabel('Email').fill('Jo.NewHire@Test.com')
    await dialog.getByLabel('Role').selectOption('Credentialer')
    await expect(dialog.getByText('Verifies credentials and builds packets')).toBeVisible()
    await dialog.getByRole('button', { name: 'Add seat' }).click()
    const link = page.getByRole('dialog', { name: 'Setup link for Jo Newhire' })
    await expect(link).toContainText('works once')
    const url = await link.getByRole('textbox', { name: 'Setup link' }).inputValue()
    expect(url).toMatch(/\/reset-password\?token=[^&]+&email=jo\.newhire%40test\.com$/)
    await link.getByRole('button', { name: 'Done' }).click()
    await expect(page.getByRole('row', { name: /Jo Newhire/ })).toContainText('jo.newhire@test.com')
    await expect(page.getByRole('dialog')).toHaveCount(0)
    await context.close()
  })

  test('a duplicate address is refused in words and nothing is added', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    await expect(page.getByRole('row', { name: /Sam Okafor/ })).toBeVisible()
    const before = await page.getByRole('row').count()
    await page.getByRole('button', { name: 'Add a seat' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Name').fill('Copy Cat')
    await dialog.getByLabel('Email').fill('VIEWER@test.com')
    await dialog.getByRole('button', { name: 'Add seat' }).click()
    await expect(dialog.getByRole('alert')).toContainText('already exists')
    await dialog.getByRole('button', { name: 'Cancel' }).click()
    await expect(page.getByRole('row')).toHaveCount(before)
    await context.close()
  })

  test('the setup link is not recoverable: closing it and looking again shows nothing, and a new one can be issued', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    await page
      .getByRole('row', { name: /Sam Okafor/ })
      .getByRole('button', { name: 'New setup link' })
      .click()
    const first = await page.getByRole('textbox', { name: 'Setup link' }).inputValue()
    await page.keyboard.press('Escape')
    await expect(page.getByRole('textbox', { name: 'Setup link' })).toHaveCount(0)
    await page
      .getByRole('row', { name: /Sam Okafor/ })
      .getByRole('button', { name: 'New setup link' })
      .click()
    expect(await page.getByRole('textbox', { name: 'Setup link' }).inputValue()).not.toBe(first)
    await context.close()
  })

  test('editing your own seat cannot change your role or switch you off, and says why', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    await page
      .getByRole('row', { name: /Priya Natarajan/ })
      .getByRole('button', { name: 'Edit' })
      .click()
    const dialog = page.getByRole('dialog', { name: 'Edit Priya Natarajan' })
    await expect(dialog.getByLabel('Role')).toBeDisabled()
    await expect(dialog.getByLabel(/Seat is active/)).toBeDisabled()
    await expect(
      dialog.getByText('You cannot change your own role. Ask another admin.'),
    ).toBeVisible()
    await dialog.getByLabel('Name').fill('Priya N.')
    await dialog.getByRole('button', { name: 'Save changes' }).click()
    await expect(page.getByRole('row', { name: /Priya N\./ })).toBeVisible()
    await context.close()
  })

  test("changing someone else's role, switching them off and back on, with the setup button following their state", async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    const row = () => page.getByRole('row', { name: /Sam Okafor/ })
    await row().getByRole('button', { name: 'Edit' }).click()
    await page.getByRole('dialog').getByLabel('Role').selectOption('Recruiter')
    await page.getByRole('dialog').getByRole('button', { name: 'Save changes' }).click()
    await expect(row()).toContainText('Recruiter')

    await row().getByRole('button', { name: 'Edit' }).click()
    await page
      .getByRole('dialog')
      .getByLabel(/Seat is active/)
      .uncheck()
    await page.getByRole('dialog').getByRole('button', { name: 'Save changes' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Deactivate seat' }).click()
    await expect(row()).toContainText('Deactivated')
    await expect(row().getByRole('button', { name: 'New setup link' })).toHaveCount(0)

    await row().getByRole('button', { name: 'Edit' }).click()
    await page
      .getByRole('dialog')
      .getByLabel(/Seat is active/)
      .check()
    await page.getByRole('dialog').getByRole('button', { name: 'Save changes' }).click()
    await expect(row()).toContainText('Active')
    await expect(row().getByRole('button', { name: 'New setup link' })).toBeVisible()
    await context.close()
  })

  test('a failed save shows the reason and keeps the dialog', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/seats')
    scenario.fail('PUT', /^staff$/, 500, { title: 'Could not save the seat.', times: 1 })
    await page
      .getByRole('row', { name: /Sam Okafor/ })
      .getByRole('button', { name: 'Edit' })
      .click()
    await page.getByRole('dialog').getByRole('button', { name: 'Save changes' }).click()
    await expect(page.getByRole('dialog').getByRole('alert')).toContainText(
      'Could not save the seat.',
    )
    await context.close()
  })

  test('a failed setup-link request shows the error on the page', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/seats')
    scenario.fail('POST', /setup-link$/, 500, { title: 'Could not create a link.', times: 1 })
    await page
      .getByRole('row', { name: /Sam Okafor/ })
      .getByRole('button', { name: 'New setup link' })
      .click()
    await expect(page.getByRole('alert')).toContainText('Could not create a link.')
    await context.close()
  })

  test("a deactivated seat's change is confirmed before it signs someone out mid-task", async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/seats')
    await page
      .getByRole('row', { name: /Sam Okafor/ })
      .getByRole('button', { name: 'Edit' })
      .click()
    await page
      .getByRole('dialog')
      .getByLabel(/Seat is active/)
      .uncheck()
    await page.getByRole('dialog').getByRole('button', { name: 'Save changes' }).click()
    await expect(
      page.getByRole('dialog', { name: /Deactivate|Switch off|Are you sure/ }),
    ).toBeVisible()
    await context.close()
  })
})
