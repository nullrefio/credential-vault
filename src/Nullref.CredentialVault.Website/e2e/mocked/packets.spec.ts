import { expect, test, type Browser } from '@playwright/test'
import { openAs, startSession, World } from './fixtures'

/** The Packets screen (choose someone, build, copy the link, revoke, access log) and what a hospital sees at the link. */

function packetFor(world: World, patch: Record<string, unknown> = {}) {
  const packet = {
    packetId: `p-${world.packets.length + 1}`,
    clinicianId: 'c-dana',
    token: `link${world.packets.length + 1}abcdefghijklmnop`,
    title: 'Seed packet',
    recipientNote: null as string | null,
    createdTimestamp: '2026-10-24T09:00:00',
    expiresTimestamp: '2026-11-07T09:00:00',
    revokedTimestamp: null as string | null,
    isClosed: false,
    itemCount: 2,
    viewCount: 0,
    lastViewedTimestamp: null,
    credentialIds: ['k-1', 'k-2'],
    includeEvidence: false,
    ...patch,
  }
  world.packets.push(packet as never)
  return packet
}

async function hospital(browser: Browser, world: World, token: string) {
  const session = await startSession(browser, { world })
  await session.page.goto(`/p/${token}`)
  return session
}

test.describe('choosing a clinician', () => {
  test('lists people to pick from, narrowed by a search, and picking one opens the builder', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets')
    await expect(page.getByRole('heading', { name: 'Choose a clinician' })).toBeVisible()
    await expect(
      page.getByRole('button', { name: /Dana Reyes|Omar Haddad|Ines Albrecht/ }),
    ).toHaveCount(3)
    await expect(page.getByText('NPI 1912345670')).toBeVisible()
    await page.getByPlaceholder('Name, NPI or email').fill('omar')
    await expect(page.getByRole('button', { name: /Dana Reyes/ })).toHaveCount(0)
    await page.getByRole('button', { name: 'Omar Haddad' }).click()
    await expect(page).toHaveURL(/clinician=c-omar/)
    await expect(page.getByText('Omar Haddad').first()).toBeVisible()
    await context.close()
  })

  test('a search with no match says so', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets')
    await page.getByPlaceholder('Name, NPI or email').fill('qqqq')
    await expect(page.getByText('No clinicians match.')).toBeVisible()
    await context.close()
  })

  test('the picker offers more than the first eight people, or a way to see them', async ({
    browser,
  }) => {
    const session = await openAs(browser, 'admin', '/staff/packets')
    session.scenario.addClinicians(20)
    await session.page.reload()
    await expect(session.page.getByRole('button', { name: /Next|More|Show all/ })).toBeVisible()
    await session.context.close()
  })

  test('"Choose someone else" and "Open record" go where they say', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    await page.getByRole('link', { name: 'Open record' }).click()
    await expect(page).toHaveURL(/\/staff\/clinicians\/c-dana$/)
    await page.goBack()
    await page.getByRole('button', { name: 'Choose someone else' }).click()
    await expect(page.getByRole('heading', { name: 'Choose a clinician' })).toBeVisible()
    await context.close()
  })

  test('a made-up clinician id shows a readable error rather than a blank builder', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets?clinician=nobody')
    await expect(page.getByRole('alert')).toContainText(/not found/i)
    await context.close()
  })
})

test.describe('building a packet', () => {
  test('offers only verified and expiring credentials, none ticked, with the button off until there is a title and a choice', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    const group = page.getByRole('group', { name: 'Credentials to include' })
    await expect(group.getByRole('checkbox')).toHaveCount(2)
    await expect(group.getByRole('checkbox', { checked: true })).toHaveCount(0)
    await expect(group).not.toContainText('Florida')
    const create = page.getByRole('button', { name: 'Create packet link' })
    await expect(create).toBeDisabled()
    await group.getByRole('checkbox').first().check()
    await expect(create).toBeDisabled()
    await page.getByLabel('Title').fill('   ')
    await expect(create).toBeDisabled() // whitespace is not a title
    await page.getByLabel('Title').fill('Review')
    await expect(create).toBeEnabled()
    await context.close()
  })

  test('the lifetime menu offers 7, 14, 30, 60 and 90 days, 14 by default', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    const select = page.getByLabel('Link stays open for')
    await expect(select).toHaveValue('14')
    expect(await select.locator('option').allTextContents()).toEqual([
      '7 days',
      '14 days',
      '30 days',
      '60 days',
      '90 days',
    ])
    await context.close()
  })

  test('creating shows the link once, with a Copy button, and clears the form for the next packet', async ({
    browser,
  }) => {
    const { page, context } = await openAs(
      browser,
      'credentialer',
      '/staff/packets?clinician=c-dana',
    )
    await context.grantPermissions(['clipboard-read', 'clipboard-write'])
    await page
      .getByRole('group', { name: 'Credentials to include' })
      .getByRole('checkbox')
      .first()
      .check()
    await page.getByLabel('Title').fill('For Mercy')
    await page.getByLabel('Who is it for?').fill('Mercy credentialing')
    await page.getByRole('button', { name: 'Create packet link' }).click()
    const notice = page.getByRole('status').filter({ hasText: 'Packet created.' })
    await expect(notice).toContainText('shown once and cannot be recovered')
    const link = await page.getByLabel('Packet link').inputValue()
    expect(link).toMatch(/^http:\/\/localhost:5694\/p\/\w{10,}$/)
    await notice.getByRole('button', { name: 'Copy link' }).click()
    await expect(notice.getByRole('button', { name: 'Copied' })).toBeVisible()
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(link)
    await expect(page.getByLabel('Title')).toHaveValue('')
    await expect(
      page
        .getByRole('group', { name: 'Credentials to include' })
        .getByRole('checkbox', { checked: true }),
    ).toHaveCount(0)
    await expect(page.getByRole('row', { name: /For Mercy/ })).toContainText('Open')
    await context.close()
  })

  test('the link is gone after a reload, and the packets table never carries it', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    await page
      .getByRole('group', { name: 'Credentials to include' })
      .getByRole('checkbox')
      .first()
      .check()
    await page.getByLabel('Title').fill('Once only')
    await page.getByRole('button', { name: 'Create packet link' }).click()
    const link = await page.getByLabel('Packet link').inputValue()
    const token = link.split('/p/')[1]
    await page.reload()
    await expect(page.getByLabel('Packet link')).toHaveCount(0)
    expect(await page.content()).not.toContain(token)
    expect(
      await page.evaluate(
        () => JSON.stringify({ ...sessionStorage }) + JSON.stringify({ ...localStorage }),
      ),
    ).not.toContain(token)
    await context.close()
  })

  test('a refusal from the server shows beside the right field and keeps the choices', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(
      browser,
      'admin',
      '/staff/packets?clinician=c-dana',
    )
    scenario.fail('POST', /^packet$/, 422, {
      body: {
        title: 'Validation failed',
        status: 422,
        errors: { Title: ['Give the packet a shorter title.'] },
      },
      times: 1,
    })
    await page
      .getByRole('group', { name: 'Credentials to include' })
      .getByRole('checkbox')
      .first()
      .check()
    await page.getByLabel('Title').fill('x'.repeat(50))
    await page.getByRole('button', { name: 'Create packet link' }).click()
    await expect(page.locator('.field .error')).toHaveText('Give the packet a shorter title.')
    await expect(
      page
        .getByRole('group', { name: 'Credentials to include' })
        .getByRole('checkbox', { checked: true }),
    ).toHaveCount(1)
    await context.close()
  })

  test('a clinician with nothing verified gets an explanation instead of an empty form', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/packets?clinician=c-ines')
    await expect(
      page.getByText('Nothing is verified yet, so there is nothing to share.'),
    ).toBeVisible()
    await context.close()
  })

  test('a viewer can open the page and see the packets list but not build or revoke', async ({
    browser,
  }) => {
    const session = await openAs(browser, 'viewer', '/staff/packets?clinician=c-dana')
    packetFor(session.world)
    await session.page.reload()
    await expect(session.page.getByRole('heading', { name: 'Build a packet' })).toHaveCount(0)
    await expect(session.page.getByRole('row', { name: /Seed packet/ })).toBeVisible()
    await expect(session.page.getByRole('button', { name: 'Revoke' })).toHaveCount(0)
    await expect(session.page.getByRole('button', { name: 'Access log' })).toBeVisible()
    await session.context.close()
  })

  test('packet creation does not double-send on a double click', async ({ browser }) => {
    const { page, context, world, scenario } = await openAs(
      browser,
      'admin',
      '/staff/packets?clinician=c-dana',
    )
    scenario.slow('POST', /^packet$/, 300)
    await page
      .getByRole('group', { name: 'Credentials to include' })
      .getByRole('checkbox')
      .first()
      .check()
    await page.getByLabel('Title').fill('Double')
    await page.getByRole('button', { name: 'Create packet link' }).dblclick()
    await expect(page.getByLabel('Packet link')).toBeVisible()
    expect(world.packets).toHaveLength(1)
    await context.close()
  })
})

test.describe('the packets list, revoking and the access log', () => {
  test('shows state, recipient, count, expiry and views; an unopened packet says "Not opened yet."', async ({
    browser,
  }) => {
    const session = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    packetFor(session.world, {
      title: 'For Mercy',
      recipientNote: 'Mercy credentialing',
      includeEvidence: true,
    })
    await session.page.reload()
    const row = session.page.getByRole('row', { name: /For Mercy/ })
    await expect(row).toContainText('For Mercy credentialing')
    await expect(row).toContainText('Evidence files shared')
    await expect(row).toContainText('7 Nov 2026, 09:00')
    await row.getByRole('button', { name: 'Access log' }).click()
    await expect(session.page.getByText('Not opened yet.')).toBeVisible()
    await expect(row.getByRole('button', { name: 'Access log' })).toHaveAttribute(
      'aria-expanded',
      'true',
    )
    await row.getByRole('button', { name: 'Access log' }).click()
    await expect(session.page.getByText('Not opened yet.')).toHaveCount(0)
    await session.context.close()
  })

  test('a hospital view raises the count and appears in the log with the address it came from', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    const packet = packetFor(staff.world, { title: 'Watched' })
    const guest = await hospital(browser, staff.world, packet.token)
    await expect(guest.page.getByRole('heading', { name: 'Watched' })).toBeVisible()
    await staff.page.reload()
    const row = staff.page.getByRole('row', { name: /Watched/ })
    await expect(row.getByRole('cell').nth(4)).toContainText('1')
    await row.getByRole('button', { name: 'Access log' }).click()
    await expect(staff.page.getByText(/Viewed · 203\.0\.113\.7/)).toBeVisible()
    await guest.context.close()
    await staff.context.close()
  })

  test('revoking asks first, says the link stops at once, and the row turns Revoked with no Revoke button', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'recruiter', '/staff/packets?clinician=c-dana')
    const packet = packetFor(staff.world, { title: 'To withdraw' })
    await staff.page.reload()
    await staff.page.getByRole('button', { name: 'Revoke' }).click()
    const dialog = staff.page.getByRole('dialog', { name: 'Revoke this packet?' })
    await expect(dialog).toContainText('stops working immediately')
    await dialog.getByRole('button', { name: 'Cancel' }).click()
    await expect(staff.page.getByRole('row', { name: /To withdraw/ })).toContainText('Open')
    await staff.page.getByRole('button', { name: 'Revoke' }).click()
    await staff.page.getByRole('dialog').getByRole('button', { name: 'Revoke link' }).click()
    await expect(staff.page.getByRole('row', { name: /To withdraw/ })).toContainText('Revoked')
    await expect(staff.page.getByRole('button', { name: 'Revoke' })).toHaveCount(0)
    const guest = await hospital(browser, staff.world, packet.token)
    await expect(
      guest.page.getByRole('heading', { name: 'This link cannot be opened' }),
    ).toBeVisible()
    await guest.context.close()
    await staff.context.close()
  })

  test('a failed revoke keeps the packet open and says why', async ({ browser }) => {
    const staff = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    packetFor(staff.world)
    await staff.page.reload()
    staff.scenario.fail('PUT', /revoke$/, 500, { title: 'Could not revoke the packet.', times: 1 })
    await staff.page.getByRole('button', { name: 'Revoke' }).click()
    await staff.page.getByRole('dialog').getByRole('button', { name: 'Revoke link' }).click()
    await expect(staff.page.getByRole('dialog').getByRole('alert')).toContainText(
      'Could not revoke',
    )
    await expect(staff.page.getByRole('row', { name: /Seed packet/ })).toContainText('Open')
    await staff.context.close()
  })

  test('an expired packet is labelled Expired, not Revoked, and cannot be revoked again', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'admin', '/staff/packets?clinician=c-dana')
    packetFor(staff.world, { title: 'Lapsed', isClosed: true })
    await staff.page.reload()
    await expect(staff.page.getByRole('row', { name: /Lapsed/ })).toContainText('Expired')
    await expect(staff.page.getByRole('button', { name: 'Revoke' })).toHaveCount(0)
    await staff.context.close()
  })

  test('the packets tab on the clinician record shows the same list, with a Build link only for those who may', async ({
    browser,
  }) => {
    const admin = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    packetFor(admin.world, { title: 'On the record' })
    await admin.page.getByRole('tab', { name: 'Packets' }).click()
    await expect(admin.page.getByRole('row', { name: /On the record/ })).toBeVisible()
    await admin.page.getByRole('link', { name: 'Build a packet' }).click()
    await expect(admin.page).toHaveURL(/\/staff\/packets\?clinician=c-dana/)
    await admin.context.close()
    const viewer = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await viewer.page.getByRole('tab', { name: 'Packets' }).click()
    await expect(viewer.page.getByRole('link', { name: 'Build a packet' })).toHaveCount(0)
    await viewer.context.close()
  })
})

test.describe('what the hospital sees', () => {
  test('a clean packet shows the standing line, the person, the note and when it is open until', async ({
    browser,
  }) => {
    const world = new World()
    world.credentials.find((c) => c.credentialId === 'k-2')!.status = 'Verified'
    const packet = packetFor(world, {
      title: 'Clean',
      recipientNote: 'Mercy credentialing',
      credentialIds: ['k-1', 'k-5'],
    })
    const { page, context } = await hospital(browser, world, packet.token)
    await expect(page.getByRole('heading', { name: 'Clean' })).toBeVisible()
    await expect(page.getByText('All 2 credentials verified and current')).toBeVisible()
    await expect(page.getByText('Credential packet for Dana Reyes')).toBeVisible()
    await expect(page.getByText('1912345670')).toBeVisible()
    await expect(page.getByText('Mercy credentialing')).toBeVisible()
    await expect(page.getByText('7 Nov 2026, 09:00')).toBeVisible()
    await expect(page.getByRole('link', { name: 'Sign in' })).toHaveCount(0)
    await context.close()
  })

  test('the standing line follows the worst credential: needs attention, then not yet verified, then expiring', async ({
    browser,
  }) => {
    const cases: [string[], RegExp][] = [
      [['k-1', 'k-3'], /1 of 2 needs attention/],
      [['k-1', 'k-4'], /1 of 2 not yet verified/],
      [['k-1', 'k-2'], /All 2 verified, 1 expiring soon/],
      [['k-6'], /1 of 1 needs attention/],
    ]
    for (const [ids, text] of cases) {
      const world = new World()
      const packet = packetFor(world, { credentialIds: ids })
      const { page, context } = await hospital(browser, world, packet.token)
      await expect(page.getByText(text)).toBeVisible()
      await context.close()
    }
  })

  test('one credential that needs attention reads as a sentence', async ({ browser }) => {
    const world = new World()
    const packet = packetFor(world, { credentialIds: ['k-6'] })
    const { page, context } = await hospital(browser, world, packet.token)
    await expect(
      page.getByText(/1 of 1 needs attention|The credential needs attention/),
    ).toBeVisible()
    await context.close()
  })

  test('a packet with no credentials says so instead of showing an empty table', async ({
    browser,
  }) => {
    const world = new World()
    const packet = packetFor(world, { credentialIds: [] })
    const { page, context } = await hospital(browser, world, packet.token)
    await expect(page.getByText('This packet has no credentials.')).toBeVisible()
    await expect(page.getByRole('table')).toHaveCount(0)
    await context.close()
  })

  test('the table shows issuer, number, expiry, status with a word, and who last checked it', async ({
    browser,
  }) => {
    const world = new World()
    const packet = packetFor(world, { credentialIds: ['k-1'] })
    const { page, context } = await hospital(browser, world, packet.token)
    const row = page.getByRole('row', { name: /RN-884213/ })
    await expect(row).toContainText('Texas Board of Nursing')
    await expect(row).toContainText('30 Jun 2027')
    await expect(row).toContainText('Verified')
    await expect(row).toContainText('2 Oct 2026')
    await expect(row).toContainText('State board data (NpiData)')
    await context.close()
  })

  test('evidence downloads are offered only when the sender allowed them', async ({ browser }) => {
    const world = new World()
    const without = packetFor(world, { credentialIds: ['k-1'], includeEvidence: false })
    const withFiles = packetFor(world, { credentialIds: ['k-1'], includeEvidence: true })
    const a = await hospital(browser, world, without.token)
    await expect(a.page.getByRole('columnheader', { name: 'Evidence files' })).toHaveCount(0)
    await a.context.close()
    const b = await hospital(browser, world, withFiles.token)
    await expect(b.page.getByRole('link', { name: /tx-board-lookup\.png/ })).toBeVisible()
    await expect(b.page.getByText('Each file you download is logged.')).toBeVisible()
    await b.context.close()
  })

  test('a link that is wrong, withdrawn or closed gets one flat message and no hint which', async ({
    browser,
  }) => {
    const world = new World()
    const revoked = packetFor(world, { revokedTimestamp: '2026-10-24T10:00:00', isClosed: true })
    for (const token of ['nope', revoked.token]) {
      const { page, context } = await hospital(browser, world, token)
      await expect(page.getByRole('heading', { name: 'This link cannot be opened' })).toBeVisible()
      await expect(
        page.getByText('not valid, has expired, or was withdrawn by the sender'),
      ).toBeVisible()
      await context.close()
    }
  })

  test('a server fault is not mistaken for a bad link: it shows the problem and a way to retry', async ({
    browser,
  }) => {
    const world = new World()
    const packet = packetFor(world)
    const session = await startSession(browser, { world })
    session.scenario.fail('GET', /^packet\/link/, 503, {
      title: 'The service is restarting.',
      times: 1,
    })
    await session.page.goto(`/p/${packet.token}`)
    await expect(session.page.getByRole('alert')).toContainText('The service is restarting.')
    await session.page.getByRole('button', { name: 'Try again' }).click()
    await expect(session.page.getByRole('heading', { name: 'Seed packet' })).toBeVisible()
    await session.context.close()
  })

  test('a view is logged once, however often the page re-renders or the tab regains focus', async ({
    browser,
  }) => {
    const world = new World()
    const packet = packetFor(world)
    const { page, context, scenario } = await hospital(browser, world, packet.token)
    await expect(page.getByRole('heading', { name: 'Seed packet' })).toBeVisible()
    await page.evaluate(() => window.dispatchEvent(new Event('focus')))
    await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')))
    await page.getByRole('button', { name: /Switch to dark theme/ }).click()
    expect(scenario.count('GET', /^packet\/link/)).toBe(1)
    expect(packet.viewCount).toBe(1)
    await context.close()
  })

  test('the packet page works without a session even when one exists in the same browser', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'admin', '/staff')
    const packet = packetFor(staff.world)
    await staff.page.goto(`/p/${packet.token}`)
    await expect(staff.page.getByRole('heading', { name: 'Seed packet' })).toBeVisible()
    expect(staff.scenario.log.filter((r) => /^packet\/link/.test(r.path))).toHaveLength(1)
    await staff.context.close()
  })

  test('the packet request carries no Authorization header, so a signed-in staff token never reaches a hospital page', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'admin', '/staff')
    const packet = packetFor(staff.world)
    const seen: (string | undefined)[] = []
    staff.page.on('request', (r) => {
      if (r.url().includes(`/api/v1/packet/${packet.token}`))
        seen.push(r.headers()['authorization'])
    })
    await staff.page.goto(`/p/${packet.token}`)
    await expect(staff.page.getByRole('heading', { name: 'Seed packet' })).toBeVisible()
    expect(seen).toEqual([undefined])
    await staff.context.close()
  })

  test('staff download the packet PDF, and the holder of the link can too, which is logged as a view', async ({ browser }) => {
    const staff = await openAs(browser, 'recruiter', '/staff/packets?clinician=c-dana')
    const packet = packetFor(staff.world, { title: 'Hospital onboarding' })
    await staff.page.reload()
    const staffDownload = staff.page.waitForEvent('download')
    await staff.page.getByRole('button', { name: 'Download PDF' }).click()
    expect((await staffDownload).suggestedFilename()).toBe('Hospital-onboarding.pdf')

    const guest = await hospital(browser, staff.world, packet.token)
    // A plain link with the token in the path: the browser saves it, and the API logs the view.
    const link = guest.page.getByRole('link', { name: 'Download PDF' })
    await expect(link).toHaveAttribute('href', `/api/v1/packet/${packet.token}/pdf`)
    await expect(link).toHaveAttribute('download', '')
    await staff.context.close()
  })
})
