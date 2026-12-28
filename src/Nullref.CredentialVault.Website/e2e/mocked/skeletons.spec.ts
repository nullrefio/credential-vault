import { expect, test, type Browser, type Page } from '@playwright/test'
import { seedSession, startSession, type Seat } from './fixtures'

/**
 * Loading states. Every screen that waits for the API shows a skeleton shaped like the page that is coming: the real
 * headings and column headers stay, the values shimmer, the region says "Loading" once, and when the data lands the
 * skeleton is gone. Each response is held back long enough to look at the skeleton, then released.
 */

const SLOW = 1500
const loading = (page: Page) => page.locator('[role="status"][aria-busy="true"]')

/** Opens `path` as `seat` with the matching API responses held back. */
async function openSlow(browser: Browser, seat: Seat, path: string, slow: RegExp[]) {
  const session = await startSession(browser)
  await seedSession(session.context, seat)
  for (const match of slow) session.scenario.slow('GET', match, SLOW)
  await session.page.goto(path)
  return session
}

test.describe('list screens', () => {
  const cases: {
    name: string
    path: string
    slow: RegExp
    headers: string[]
    loaded: (page: Page) => ReturnType<Page['locator']>
  }[] = [
    {
      name: 'clinicians',
      path: '/staff/clinicians',
      slow: /^clinician$/,
      headers: ['Name', 'Profession', 'NPI', 'Brand', 'Email'],
      loaded: (page) => page.getByRole('link', { name: 'Dana Reyes' }),
    },
    {
      name: 'verification queue',
      path: '/staff/verification',
      slow: /^verification\/queue$/,
      headers: ['Clinician', 'Credential', 'Number', 'Expires', 'Status'],
      loaded: (page) => page.getByRole('row', { name: /Omar/ }),
    },
    {
      name: 'alerts',
      path: '/staff/alerts',
      slow: /^alert$/,
      headers: ['Alert', 'Clinician', 'Raised'],
      loaded: (page) => page.getByRole('link', { name: 'Ines Albrecht' }).first(),
    },
    {
      name: 'staff seats',
      path: '/staff/seats',
      slow: /^staff$/,
      headers: ['Name', 'Role', 'Seat', 'Last signed in'],
      loaded: (page) => page.getByText('admin@test.com'),
    },
  ]

  for (const c of cases) {
    test(`${c.name}: a table skeleton with the real headers, then the rows`, async ({
      browser,
    }) => {
      const { page, context } = await openSlow(browser, 'admin', c.path, [c.slow])
      const region = loading(page).first()
      await expect(region).toBeVisible()
      await expect(region).toContainText('Loading')
      for (const header of c.headers)
        await expect(page.locator('.sk-table th', { hasText: header }).first()).toBeVisible()
      await expect(page.locator('.sk-table tbody tr').first()).toBeVisible()
      // Loaded: the skeleton is gone and the data is there.
      await expect(c.loaded(page)).toBeVisible({ timeout: 10_000 })
      await expect(page.locator('.sk')).toHaveCount(0)
      await expect(loading(page)).toHaveCount(0)
      await context.close()
    })
  }

  test('the dashboard shows figure, list and table skeletons together', async ({ browser }) => {
    const { page, context } = await openSlow(browser, 'admin', '/staff', [
      /^alert$/,
      /^credential$/,
      /^verification\/queue$/,
    ])
    await expect(page.getByRole('link', { name: /Open alerts/ }).locator('.sk')).toBeVisible()
    await expect(page.locator('section[aria-labelledby="alerts-heading"] .sk-list')).toBeVisible()
    await expect(
      page.locator('section[aria-labelledby="expiring-heading"] .sk-table th', {
        hasText: 'Expires',
      }),
    ).toBeVisible()
    await expect(page.getByRole('link', { name: 'Ines Albrecht' }).first()).toBeVisible({
      timeout: 10_000,
    })
    await expect(page.locator('.sk')).toHaveCount(0)
    await context.close()
  })
})

test.describe('a clinician record', () => {
  test('shows the avatar, name and the real tab names while the clinician loads', async ({
    browser,
  }) => {
    const { page, context } = await openSlow(browser, 'admin', '/staff/clinicians/c-dana', [
      /^clinician\/c-dana$/,
    ])
    await expect(page.locator('.sk-tabs')).toContainText('Credentials')
    await expect(page.locator('.sk-tabs')).toContainText('Exclusion checks')
    await expect(page.locator('.person .sk.circle')).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Dana Reyes' })).toBeVisible({ timeout: 10_000 })
    await expect(page.locator('.sk')).toHaveCount(0)
    await context.close()
  })

  const tabs: { tab: string; slow: RegExp; header: string; loaded: RegExp }[] = [
    { tab: 'credentials', slow: /^credential$/, header: 'Issued by', loaded: /Florida/ },
    {
      tab: 'exclusions',
      slow: /^exclusion-check\/clinician\//,
      header: 'Result',
      loaded: /OIG|LEIE|SAM/,
    },
    {
      tab: 'documents',
      slow: /^credential-document\/clinician\//,
      header: 'Uploaded',
      loaded: /\.(pdf|png|jpg)/i,
    },
    { tab: 'references', slow: /^reference\/clinician\//, header: 'Referee', loaded: /@/ },
    { tab: 'packets', slow: /^packet\/clinician\//, header: 'Open until', loaded: /./ },
  ]
  for (const t of tabs) {
    test(`the ${t.tab} tab shows a table skeleton under its own heading`, async ({ browser }) => {
      const { page, context } = await openSlow(
        browser,
        'admin',
        `/staff/clinicians/c-dana?tab=${t.tab}`,
        [t.slow],
      )
      await expect(page.getByRole('heading', { name: 'Dana Reyes' })).toBeVisible()
      await expect(page.locator('.sk-table th', { hasText: t.header }).first()).toBeVisible()
      await expect(loading(page).first()).toContainText('Loading')
      // Released: whatever the tab holds replaces the skeleton.
      await expect(page.locator('.sk')).toHaveCount(0, { timeout: 10_000 })
      await context.close()
    })
  }
})

test.describe('the packet builder', () => {
  test('shows a list skeleton while the clinician picker loads', async ({ browser }) => {
    const { page, context } = await openSlow(browser, 'admin', '/staff/packets', [/^clinician$/])
    await expect(page.getByRole('heading', { name: 'Choose a clinician' })).toBeVisible()
    await expect(page.locator('.sk-list')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Dana Reyes' })).toBeVisible({ timeout: 10_000 })
    await expect(page.locator('.sk')).toHaveCount(0)
    await context.close()
  })

  test('shows the credential checklist as a skeleton while the credentials load', async ({
    browser,
  }) => {
    const { page, context } = await openSlow(browser, 'admin', '/staff/packets?clinician=c-dana', [
      /^credential$/,
    ])
    await expect(page.getByRole('heading', { name: 'Build a packet' })).toBeVisible()
    await expect(page.locator('.sk-fieldset legend')).toHaveText('Credentials to include')
    await expect(page.getByRole('checkbox').first()).toBeVisible({ timeout: 10_000 })
    await expect(page.locator('.sk')).toHaveCount(0)
    await context.close()
  })
})

test.describe("a clinician's own page", () => {
  test('shows list and table skeletons for attention, credentials and documents', async ({
    browser,
  }) => {
    const { page, context } = await openSlow(browser, 'clinician', '/me', [
      /^credential$/,
      /^credential-document\/clinician\//,
    ])
    await expect(page.getByRole('heading', { name: 'My credentials' })).toBeVisible()
    await expect(page.locator('.sk-list')).toBeVisible()
    await expect(page.locator('.sk-table th', { hasText: 'Issued by' })).toBeVisible()
    await expect(page.locator('.sk-table th', { hasText: 'Uploaded' })).toBeVisible()
    await expect(page.locator('.sk')).toHaveCount(0, { timeout: 10_000 })
    await context.close()
  })
})

test.describe('around the page', () => {
  test('a saved session shows the sidebar frame and a page skeleton while the API says who you are', async ({
    browser,
  }) => {
    const { page, context } = await openSlow(browser, 'admin', '/staff', [/^auth\/me$/])
    await expect(page.locator('.sidebar .sk').first()).toBeVisible()
    await expect(page.locator('.sidebar')).toContainText('Credential Vault')
    await expect(loading(page).first()).toContainText('Signing you in')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible({ timeout: 10_000 })
    await expect(page.locator('.sk')).toHaveCount(0)
    await context.close()
  })

  test('opening a reference link shows a form skeleton', async ({ browser }) => {
    const session = await startSession(browser)
    session.scenario.referees.push({
      referenceRequestId: 'r-open',
      clinicianId: 'c-dana',
      refereeName: 'Dr. Open Link',
      refereeEmail: 'open@example.org',
      status: 'Requested',
      requestedTimestamp: '2026-10-24T09:00:00',
      expiresTimestamp: '2026-11-07T09:00:00',
      token: 'open-ref-token',
      response: null,
    })
    session.scenario.slow('GET', /^reference\/form/, SLOW)
    await session.page.goto('/r/open-ref-token')
    await expect(loading(session.page).first()).toContainText('Opening the reference form')
    await expect(session.page.locator('.centered .sk-field').first()).toBeVisible()
    await expect(session.page.getByRole('heading', { name: /Reference for/ })).toBeVisible({
      timeout: 10_000,
    })
    await expect(session.page.locator('.sk')).toHaveCount(0)
    await session.context.close()
  })

  test('with reduced motion the skeleton holds still', async ({ browser }) => {
    const session = await startSession(browser)
    await session.page.emulateMedia({ reducedMotion: 'reduce' })
    await seedSession(session.context, 'admin')
    // Held for a long time: the check must finish before the data lands, even on a slow first compile.
    session.scenario.slow('GET', /^alert$/, 8000)
    await session.page.goto('/staff/alerts')
    // The page's own skeleton, not the one shown while its code loads.
    await expect(session.page.getByRole('heading', { name: 'Alerts' })).toBeVisible()
    const block = session.page.locator('.sk-table tbody .sk').first()
    await expect(block).toBeVisible()
    expect(await block.evaluate((el) => getComputedStyle(el).animationName)).toBe('none')
    await session.context.close()
  })
})
