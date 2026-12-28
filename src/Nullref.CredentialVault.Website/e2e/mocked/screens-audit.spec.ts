import { test } from '@playwright/test'
import { auditScreen } from './audit'
import { addLakeviewStory, openAs, startSession, type Seat, type Session } from './fixtures'
import { World } from './world'

/**
 * Every screen the site has, opened the way a person would reach it, then audited the same way: one h1, a title, a clean console,
 * no accessibility violations in light or dark, and no sideways scroll at phone width. One test per screen so the report names
 * the screens that have problems rather than stopping at the first.
 */

function seededWorld() {
  const world = new World()
  world.packets.push({
    packetId: 'p-seed',
    clinicianId: 'c-dana',
    token: 'seedtoken1234567890',
    title: 'Mercy General review',
    recipientNote: 'Mercy General credentialing office',
    createdTimestamp: '2026-10-24T09:00:00',
    expiresTimestamp: '2026-11-07T09:00:00',
    revokedTimestamp: null,
    isClosed: false,
    itemCount: 2,
    viewCount: 0,
    lastViewedTimestamp: null,
    credentialIds: ['k-1', 'k-2'],
    includeEvidence: true,
  })
  return world
}

const PUBLIC: { name: string; path: string }[] = [
  { name: 'home', path: '/' },
  { name: 'login', path: '/login' },
  { name: 'forgot password', path: '/forgot-password' },
  { name: 'reset password (incomplete link)', path: '/reset-password' },
  {
    name: 'reset password (full link)',
    path: '/reset-password?token=abc123&email=someone@example.com',
  },
  { name: 'packet (good link)', path: '/p/seedtoken1234567890' },
  { name: 'packet (bad link)', path: '/p/nope' },
  { name: 'referee form (bad link)', path: '/r/nope' },
  { name: 'not found', path: '/no/such/page' },
  { name: 'ROI calculator', path: '/roi' },
  { name: 'features', path: '/features' },
]

for (const screen of PUBLIC) {
  test(`public: ${screen.name}`, async ({ browser }) => {
    const session = await startSession(browser, { world: seededWorld() })
    await session.page.goto(screen.path)
    await auditScreen(session, screen.name)
    await session.context.close()
  })
}

test('public: referee form (good link)', async ({ browser }) => {
  const session = await startSession(browser, { world: seededWorld() })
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
  await session.page.goto('/r/open-ref-token')
  await auditScreen(session, 'referee form')
  await session.context.close()
})

const STAFF: { name: string; path: string }[] = [
  { name: 'dashboard', path: '/staff' },
  { name: 'clinicians', path: '/staff/clinicians' },
  { name: 'verification queue', path: '/staff/verification' },
  { name: 'alerts', path: '/staff/alerts' },
  { name: 'packets (choose a clinician)', path: '/staff/packets' },
  { name: 'packets (builder)', path: '/staff/packets?clinician=c-dana' },
  { name: 'staff seats', path: '/staff/seats' },
  { name: 'integrations', path: '/staff/integrations' },
  { name: 'insights', path: '/staff/insights' },
  { name: 'insights ROI', path: '/staff/insights/roi' },
  { name: 'reports', path: '/staff/reports' },
  { name: 'assignments', path: '/staff/assignments' },
  { name: 'facilities', path: '/staff/facilities' },
  { name: 'facility', path: '/staff/facilities/f-1' },
  { name: 'messages', path: '/staff/messages' },
  { name: 'message templates', path: '/staff/settings/templates' },
  { name: 'health items', path: '/staff/settings/health-items' },
  { name: 'attestation statements', path: '/staff/settings/attestations' },
]

for (const screen of STAFF) {
  test(`admin: ${screen.name}`, async ({ browser }) => {
    const session = await openAs(browser, 'admin', screen.path, { world: seededWorld() })
    await auditScreen(session, screen.name)
    await session.context.close()
  })
}

test('admin: assignment with gaps and VMS section', async ({ browser }) => {
  const session = await openAs(browser, 'admin', '/staff', { world: seededWorld() })
  addLakeviewStory(session.scenario, session.world)
  await session.page.goto('/staff/assignments/as-lake')
  await auditScreen(session, 'assignment')
  await session.context.close()
})

test('clinician: checklist page', async ({ browser }) => {
  const staff = await openAs(browser, 'admin', '/staff', { world: seededWorld() })
  addLakeviewStory(staff.scenario, staff.world)
  const dana = await openAs(browser, 'clinician', '/me', { world: staff.world, scenario: staff.scenario })
  await dana.page.goto('/me/checklists/cl-lake')
  await dana.page.getByRole('heading', { level: 1 }).waitFor()
  await auditScreen(dana, 'clinician checklist')
  await staff.context.close()
  await dana.context.close()
})

const TABS = ['Credentials', 'Health & screening', 'Exclusion checks', 'Documents', 'References', 'Checklists', 'Messages', 'Assignments', 'Packets']
for (const tab of TABS) {
  test(`admin: clinician record, ${tab} tab`, async ({ browser }) => {
    const session = await openAs(browser, 'admin', '/staff/clinicians/c-dana', {
      world: seededWorld(),
    })
    await session.page.getByRole('tab', { name: tab }).click()
    await auditScreen(session, `clinician record / ${tab}`)
    await session.context.close()
  })
}

test('admin: dialogs (add clinician, verify, add credential, add seat)', async ({ browser }) => {
  const session: Session = await openAs(browser, 'admin', '/staff/clinicians', {
    world: seededWorld(),
  })
  const { page } = session
  await page.getByRole('button', { name: 'Add a clinician' }).click()
  await auditScreen(session, 'add clinician dialog')
  await page.keyboard.press('Escape')

  await page.goto('/staff/verification')
  await page
    .getByRole('row', { name: /Omar Haddad/ })
    .getByRole('button', { name: 'Verify' })
    .click()
  await auditScreen(session, 'verify dialog')
  await page.keyboard.press('Escape')

  await page.goto('/staff/clinicians/c-dana')
  await page.getByRole('button', { name: 'Add a credential' }).click()
  await auditScreen(session, 'add credential dialog')
  await page.keyboard.press('Escape')

  await page.goto('/staff/seats')
  await page.getByRole('button', { name: 'Add a seat' }).click()
  await auditScreen(session, 'add seat dialog')
  await session.context.close()
})

const SEATS: Seat[] = ['viewer', 'recruiter', 'credentialer']
for (const seat of SEATS) {
  test(`${seat}: dashboard and clinician record`, async ({ browser }) => {
    const session = await openAs(browser, seat, '/staff', { world: seededWorld() })
    await auditScreen(session, `${seat} dashboard`)
    await session.page.goto('/staff/clinicians/c-dana')
    await auditScreen(session, `${seat} clinician record`)
    await session.context.close()
  })
}

test('clinician: my credentials', async ({ browser }) => {
  const session = await openAs(browser, 'clinician', '/me', { world: seededWorld() })
  await auditScreen(session, 'my credentials')
  await session.context.close()
})
