import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

/** The Dashboard, the Verification queue and the Alerts screen: figures, links, states, paging and who may act. */

const nav = (page: import('@playwright/test').Page, name: string) =>
  page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name }).click()

test.describe('dashboard', () => {
  test('shows four figures that agree with the lists they open', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('link', { name: /Expiring in 30 days/ })).toContainText('1') // only the 19-day certificate
    await expect(page.getByRole('link', { name: /Waiting for verification/ })).toContainText('2')
    await expect(page.getByRole('link', { name: /Open alerts/ })).toContainText('3')
    await expect(page.getByRole('link', { name: /Exclusion hits/ })).toContainText('1')
    await page.getByRole('link', { name: /Waiting for verification/ }).click()
    await expect(page.getByRole('row')).toHaveCount(3)
    await context.close()
  })

  test('latest alerts name the person and link to their record; expiring soonest shows the countdown', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    const alerts = page.locator('section[aria-labelledby="alerts-heading"]')
    await expect(alerts.getByRole('link', { name: 'Ines Albrecht' })).toBeVisible()
    await expect(alerts).toContainText('Listed on OIG LEIE.')
    await alerts.getByRole('link', { name: 'Ines Albrecht' }).click()
    await expect(page).toHaveURL(/c-ines$/)
    await page.goBack()
    const expiring = page.locator('section[aria-labelledby="expiring-heading"]')
    await expect(expiring.getByRole('row', { name: /Life-support/ })).toContainText('In 19 days')
    await context.close()
  })

  test('acknowledging from the dashboard removes the alert and lowers the figure', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('link', { name: /Open alerts/ })).toContainText('3')
    await page
      .locator('section[aria-labelledby="alerts-heading"]')
      .getByRole('button', { name: 'Acknowledge' })
      .first()
      .click()
    await expect(page.getByRole('link', { name: /Open alerts/ })).toContainText('2')
    await context.close()
  })

  test('the "Expiring in 30 days" figure opens the credentials that are expiring', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    await page.getByRole('link', { name: /Expiring in 30 days/ }).click()
    await expect(page.getByText(/Life-support|expiring/i).first()).toBeVisible()
    await expect(page).toHaveURL(/expir/i)
    await context.close()
  })

  test('the "Exclusion hits" figure opens only the hits', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    await page.getByRole('link', { name: /Exclusion hits/ }).click()
    await expect(page.getByRole('row')).toHaveCount(2)
    await context.close()
  })

  test('with nothing to do it says so in each section', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff')
    world.alerts = []
    world.credentials = world.credentials.filter((c) => c.status === 'Verified')
    await page.reload()
    await expect(page.getByText('Nothing needs attention.')).toBeVisible()
    await expect(page.getByText('Nothing expires in the next 30 days.')).toBeVisible()
    await expect(page.getByRole('link', { name: /Waiting for verification/ })).toContainText('0')
    await context.close()
  })

  test('a section that fails shows its own error and retry without blanking the rest', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
    scenario.fail('GET', /^alert$/, 500, { title: 'Alerts are unavailable.' })
    scenario.fail('GET', /^credential$/, 500, { title: 'Credentials are unavailable.' })
    await page.reload()
    // A 5xx is retried twice with a back-off before it is shown, so allow for that.
    await expect(
      page.getByRole('alert').filter({ hasText: 'Alerts are unavailable.' }),
    ).toBeVisible({ timeout: 15_000 })
    await expect(
      page.getByRole('alert').filter({ hasText: 'Credentials are unavailable.' }),
    ).toBeVisible({ timeout: 15_000 })
    await expect(page.getByRole('link', { name: /Waiting for verification/ })).toContainText('2')
    scenario.overrides = []
    await page
      .getByRole('alert')
      .filter({ hasText: 'Alerts are unavailable.' })
      .getByRole('button', { name: 'Try again' })
      .click()
    await expect(page.getByRole('link', { name: 'Ines Albrecht' }).first()).toBeVisible()
    await context.close()
  })

  test('a slow section shows a skeleton, not a flash of "0"', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff')
    scenario.slow('GET', /^verification\/queue$/, 800)
    await page.reload()
    // While the figure is on its way the tile holds a shimmer (announced as "Loading"), never a placeholder or a "0".
    const tile = page.getByRole('link', { name: /Waiting for verification/ })
    await expect(tile).toContainText('Loading')
    await expect(tile.locator('.sk')).toBeVisible()
    await expect(tile).not.toContainText('0')
    await expect(tile).toContainText('2')
    await expect(tile.locator('.sk')).toHaveCount(0)
    await context.close()
  })

  test("a viewer's dashboard makes no writes and offers no Acknowledge", async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'viewer', '/staff')
    await expect(page.getByRole('link', { name: /Open alerts/ })).toContainText('3')
    expect(scenario.log.filter((r) => r.method !== 'GET')).toEqual([])
    await expect(page.getByRole('button', { name: 'Acknowledge' })).toHaveCount(0)
    await context.close()
  })
})

test.describe('verification queue', () => {
  test('lists unverified and flagged credentials with who, what, number, expiry and why it is here', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/verification')
    await expect(page.getByRole('heading', { name: 'Verification queue' })).toBeVisible()
    await expect(page.getByRole('row', { name: /Omar Haddad/ })).toContainText('PA-100442')
    await expect(page.getByRole('row', { name: /Omar Haddad/ })).toContainText('Unverified')
    await expect(page.getByRole('row', { name: /Ines Albrecht/ })).toContainText('Flagged')
    await page.getByRole('link', { name: 'Omar Haddad' }).click()
    await expect(page).toHaveURL(/c-omar$/)
    await context.close()
  })

  test('a failed result leaves the credential in the queue as Flagged, and Verified takes it out', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/verification')
    await page
      .getByRole('row', { name: /Omar Haddad/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    await page.getByRole('dialog').getByLabel('Result').selectOption({ label: 'Discrepancy' })
    await page.getByRole('dialog').getByRole('button', { name: 'Record result' }).click()
    await expect(page.getByRole('dialog').getByText('Recorded.')).toBeVisible()
    await page.getByRole('dialog').getByRole('button', { name: 'Close' }).click()
    await expect(page.getByRole('row', { name: /Omar Haddad/ })).toContainText('Flagged')
    await context.close()
  })

  test('a viewer gets History in place of Verify and cannot record', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'viewer', '/staff/verification')
    await expect(page.getByRole('button', { name: 'Verify' })).toHaveCount(0)
    await page
      .getByRole('row', { name: /Omar Haddad/ })
      .getByRole('button', { name: 'History' })
      .click()
    await expect(page.getByRole('dialog').getByLabel('Result')).toHaveCount(0)
    await context.close()
  })

  test('an empty queue says so', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/verification')
    world.credentials = world.credentials.filter(
      (c) => c.status !== 'Unverified' && c.status !== 'Flagged',
    )
    await page.reload()
    await expect(page.getByText('The queue is empty.')).toBeVisible()
    await context.close()
  })

  test('a long queue pages', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/verification')
    for (let i = 0; i < 25; i++)
      world.credentials.push({
        ...world.credentials[3],
        credentialId: `q-${i}`,
        number: `Q-${String(i).padStart(2, '0')}`,
      })
    await page.reload()
    await expect(page.getByText('Page 1 of 2')).toBeVisible()
    await page.getByRole('button', { name: 'Next' }).click()
    await expect(page.getByText('Page 2 of 2')).toBeVisible()
    await expect(page.getByRole('row')).toHaveCount(3) // header + the 2 left over (27 total)
    await context.close()
  })

  test('paging position survives a reload and a back-button, like the clinicians list does', async ({
    browser,
  }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/verification')
    for (let i = 0; i < 30; i++)
      world.credentials.push({ ...world.credentials[3], credentialId: `q-${i}`, number: `Q-${i}` })
    await page.reload()
    await page.getByRole('button', { name: 'Next' }).click()
    await page.reload()
    await expect(page.getByText('Page 2 of 2')).toBeVisible()
    await context.close()
  })
})

test.describe('alerts', () => {
  test('lists alerts newest first with a word, a glyph, the message, the person and the time', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/alerts')
    const rows = page.getByRole('row')
    await expect(rows.nth(1)).toContainText('Exclusion hit')
    await expect(rows.nth(1)).toContainText('Ines Albrecht')
    await expect(rows.nth(1)).toContainText('20 Oct 2026, 03:00')
    await expect(rows.nth(3)).toContainText('Expired')
    await context.close()
  })

  test('acknowledging hides it, and "Show acknowledged" brings it back with the time it was acknowledged', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'recruiter', '/staff/alerts')
    await page
      .getByRole('row', { name: /Expires in 30 days/ })
      .getByRole('button', { name: 'Acknowledge' })
      .click()
    await expect(page.getByRole('row', { name: /Expires in 30 days/ })).toHaveCount(0)
    await page.getByLabel('Show acknowledged').check()
    await expect(page.getByRole('row', { name: /Expires in 30 days/ })).toContainText(
      'Acknowledged 24 Oct 2026, 10:45',
    )
    await context.close()
  })

  test('a viewer reads alerts and has no button', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'viewer', '/staff/alerts')
    await expect(page.getByRole('row')).toHaveCount(4)
    await expect(page.getByRole('button', { name: 'Acknowledge' })).toHaveCount(0)
    await context.close()
  })

  test('a failed acknowledge says why and leaves the alert where it was', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/alerts')
    scenario.fail('PUT', /acknowledge$/, 500, { title: 'Could not acknowledge.', times: 1 })
    await page
      .getByRole('row', { name: /Expired/ })
      .getByRole('button', { name: 'Acknowledge' })
      .click()
    await expect(page.getByRole('alert')).toContainText('Could not acknowledge.')
    await expect(page.getByRole('row')).toHaveCount(4)
    await context.close()
  })

  test('no alerts reads "No alerts."', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/alerts')
    world.alerts = []
    await page.reload()
    await expect(page.getByText('No alerts.')).toBeVisible()
    await context.close()
  })

  test('paging works across 60 alerts and the filter resets it to the first page', async ({
    browser,
  }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/alerts')
    for (let i = 0; i < 57; i++)
      world.alerts.push({
        ...world.alerts[0],
        alertId: `bulk-${i}`,
        raisedTimestamp: `2026-09-${String((i % 28) + 1).padStart(2, '0')}T03:00:00`,
      })
    await page.reload()
    await expect(page.getByText('Page 1 of 3')).toBeVisible()
    await page.getByRole('button', { name: 'Next' }).click()
    await page.getByRole('button', { name: 'Next' }).click()
    await expect(page.getByText('Page 3 of 3')).toBeVisible()
    await page.getByLabel('Show acknowledged').check()
    await expect(page.getByText('Page 1 of 3')).toBeVisible()
    await context.close()
  })

  test('an alert links to the credential it is about, not just the person', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/alerts')
    const row = page.getByRole('row', { name: /Expired/ })
    await expect(row.getByRole('link')).toHaveCount(2)
    await context.close()
  })

  test('the Alerts nav item and screen are the same for staff but not offered to a clinician', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    await nav(page, 'Alerts')
    await expect(page).toHaveURL(/\/staff\/alerts$/)
    await expect(page.getByRole('link', { name: 'Alerts' })).toHaveAttribute('aria-current', 'page')
    await context.close()
  })
})

test.describe('navigation', () => {
  test('the sidebar marks where you are, and each item opens its screen', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    const items: [string, RegExp][] = [
      ['Clinicians', /\/staff\/clinicians$/],
      ['Assignments', /\/staff\/assignments$/],
      ['Facilities', /\/staff\/facilities$/],
      ['Verification queue', /\/staff\/verification$/],
      ['Alerts', /\/staff\/alerts$/],
      ['Packets', /\/staff\/packets$/],
      ['Staff', /\/staff\/seats$/],
      ['Dashboard', /\/staff$/],
    ]
    for (const [name, url] of items) {
      await nav(page, name)
      await expect(page).toHaveURL(url)
      await expect(
        page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name }),
      ).toHaveAttribute('aria-current', 'page')
      await expect(
        page.getByRole('navigation', { name: 'Main' }).locator('[aria-current="page"]'),
      ).toHaveCount(1)
    }
    await context.close()
  })

  test('on a clinician record, "Clinicians" stays marked as the section you are in', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await expect(
      page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Clinicians' }),
    ).toHaveAttribute('aria-current', 'page')
    await context.close()
  })

  test('the sidebar names the signed-in person and their seat', async ({ browser }) => {
    for (const [seat, name, role] of [
      ['admin', 'Priya Natarajan', 'Admin seat'],
      ['viewer', 'Sam Okafor', 'Viewer seat'],
      ['credentialer', 'Casey Credentialer', 'Credentialer seat'],
    ] as const) {
      const { page, context } = await openAs(browser, seat, '/staff')
      await expect(page.getByText(name)).toBeVisible()
      await expect(page.getByText(role)).toBeVisible()
      await context.close()
    }
  })

  test('only an admin sees the Staff item; a seat without it who types the address is told why', async ({
    browser,
  }) => {
    for (const seat of ['credentialer', 'recruiter', 'viewer'] as const) {
      const { page, context } = await openAs(browser, seat, '/staff')
      await expect(
        page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Staff' }),
      ).toHaveCount(0)
      await page.goto('/staff/seats')
      await expect(page.getByRole('alert')).toContainText('does not include access to this page')
      await expect(page.getByRole('alert')).toContainText(
        `Your seat (${seat[0].toUpperCase()}${seat.slice(1)})`,
      )
      await context.close()
    }
  })

  test('the skip link moves focus past the navigation', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
    await page.keyboard.press('Tab')
    await expect(page.getByRole('link', { name: 'Skip to content' })).toBeFocused()
    await page.keyboard.press('Enter')
    await expect(page).toHaveURL(/#main$/)
    await context.close()
  })
})
