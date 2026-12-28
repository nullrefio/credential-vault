import { expect, test } from '@playwright/test'
import { EMAIL, login, openAs, seedSession, signInAs, startSession } from './fixtures'
import { PASSWORD } from './world'

/**
 * Every way into and out of the site: the login form and its failures, session lifetime, who lands where, deep links, and the
 * two password pages. Several of these pinned defects found by the first audit; those are fixed and now guard against
 * regressions. See e2e/FINDINGS.md.
 */

test.describe('login form', () => {
  test('a wrong password and an unknown address get the same plain message, and the form stays usable', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await login(page, 'admin', 'wrong-password')
    await expect(page.getByRole('alert')).toHaveText(
      'That email and password do not match an active account.',
    )
    await page.getByLabel('Email').fill('nobody@test.com')
    await page.getByLabel('Password').fill('whatever-1')
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page.getByRole('alert')).toHaveText(
      'That email and password do not match an active account.',
    )
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeEnabled()
    await expect(page).toHaveURL(/\/login$/)
    await context.close()
  })

  test('Sign in stays disabled until both fields have something, and Enter submits', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/login')
    await page.getByLabel('Email').fill('')
    await page.getByLabel('Password').fill('')
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeDisabled()
    await page.getByLabel('Email').fill(EMAIL.admin)
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeDisabled()
    await page.getByLabel('Password').fill(PASSWORD)
    await page.getByLabel('Password').press('Enter')
    await expect(page).toHaveURL(/\/staff$/)
    await context.close()
  })

  test('a locked account, a rate limit and a server fault each show a message and leave the form usable', async ({
    browser,
  }) => {
    const { page, context, scenario } = await startSession(browser)
    for (const [status, title, shown] of [
      [423, 'This account is locked for 15 minutes.', /locked/i],
      [429, 'Too many attempts. Try again in a minute.', /too many/i],
      [500, 'Something went wrong on our side.', /went wrong/i],
    ] as const) {
      scenario.overrides = []
      scenario.fail('POST', /^auth\/login$/, status, { title })
      await login(page, 'admin')
      await expect(page.getByRole('alert')).toContainText(shown)
      await expect(page.getByRole('button', { name: 'Sign in' })).toBeEnabled()
      await expect(page).toHaveURL(/\/login$/)
    }
    await context.close()
  })

  test('losing the network shows plain words, not the browser\'s "Failed to fetch"', async ({
    browser,
  }) => {
    const { page, context, scenario } = await startSession(browser)
    scenario.abort('POST', /^auth\/login$/)
    await login(page, 'admin')
    await expect(page.getByRole('alert')).not.toContainText('Failed to fetch')
    await context.close()
  })

  test('signing in works for every seat and each lands on its own home', async ({ browser }) => {
    for (const seat of ['admin', 'credentialer', 'recruiter', 'viewer'] as const) {
      const { page, context } = await startSession(browser)
      await signInAs(page, seat)
      await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
      await context.close()
    }
    const { page, context } = await startSession(browser)
    await signInAs(page, 'clinician')
    await expect(page.getByRole('heading', { name: 'My credentials' })).toBeVisible()
    await context.close()
  })

  test('the demo buttons sign in as that role, and an unknown demo key does nothing', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/login?demo=bogus')
    await expect(page.getByRole('heading', { name: 'Try the demo' })).toBeVisible()
    await expect(page).toHaveURL(/\/login/)
    await page.goto('/login?demo=viewer')
    await expect(page).toHaveURL(/\/staff$/)
    await expect(page.getByText('Viewer seat')).toBeVisible()
    await context.close()
  })
})

test.describe('sessions', () => {
  test.slow() // these wait out the retry back-off on a busy machine
  test('a reload keeps you signed in; sign out ends it and the back button cannot reopen the page', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await signInAs(page, 'admin')
    await page.reload()
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()

    await page.getByRole('button', { name: 'Sign out' }).click()
    await expect(page).toHaveURL(/\/login$/)
    expect(await page.evaluate(() => sessionStorage.getItem('credentialvault:token'))).toBeNull()
    await page.goBack()
    await expect(page).toHaveURL(/\/login/)
    await context.close()
  })

  test('the session lives in this tab only: a new tab starts signed out', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await signInAs(page, 'admin')
    const second = await context.newPage()
    await second.goto('/staff')
    await expect(second).toHaveURL(/\/login/)
    await context.close()
  })

  test('a token the API no longer accepts sends you to sign in rather than showing a broken page', async ({
    browser,
  }) => {
    const session = await startSession(browser)
    await seedSession(session.context, 'admin')
    session.scenario.fail('GET', /^auth\/me$/, 401)
    await session.page.goto('/staff')
    await expect(session.page).toHaveURL(/\/login/)
    await session.context.close()
  })

  test('a session that expires mid-visit signs you out on the next request', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
    scenario.fail('GET', /^alert/, 401)
    await page
      .getByRole('navigation', { name: 'Main' })
      .getByRole('link', { name: 'Alerts' })
      .click()
    await expect(page).toHaveURL(/\/login/)
    await context.close()
  })

  test('a 423 (account locked or seat switched off) mid-visit also signs you out', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
    scenario.fail('GET', /^clinician/, 423)
    await page
      .getByRole('navigation', { name: 'Main' })
      .getByRole('link', { name: 'Clinicians' })
      .click()
    await expect(page).toHaveURL(/\/login/)
    await context.close()
  })

  test('a 403 is an answer, not a sign-out: the page says so and the session survives', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'viewer', '/staff')
    scenario.fail('GET', /^alert/, 403, { title: 'Forbidden' })
    await page
      .getByRole('navigation', { name: 'Main' })
      .getByRole('link', { name: 'Alerts' })
      .click()
    await expect(page.getByRole('alert')).toContainText('Forbidden')
    await expect(page).toHaveURL(/\/staff\/alerts/)
    await expect(page.getByRole('navigation', { name: 'Main' })).toBeVisible()
    await context.close()
  })

  test('a seat switched off while signed in is signed out on its next request', async ({
    browser,
  }) => {
    test.slow() // the whole suite runs in parallel on a busy machine
    const { page, context, world } = await openAs(browser, 'viewer', '/staff')
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
    world.staff.find((s) => s.email === EMAIL.viewer)!.isActive = false
    await page
      .getByRole('navigation', { name: 'Main' })
      .getByRole('link', { name: 'Clinicians' })
      .click()
    await expect(page).toHaveURL(/\/login/)
    await context.close()
  })
})

test.describe('who lands where', () => {
  test('a signed-in visitor is moved off the front page and the login page to their own home', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'admin', '/')
    await expect(staff.page).toHaveURL(/\/staff$/)
    await staff.page.goto('/login')
    await expect(staff.page).toHaveURL(/\/staff$/)
    await staff.context.close()

    const clinician = await openAs(browser, 'clinician', '/')
    await expect(clinician.page).toHaveURL(/\/me$/)
    await clinician.page.goto('/login')
    await expect(clinician.page).toHaveURL(/\/me$/)
    await clinician.context.close()
  })

  test('staff are sent from /me to the dashboard; clinicians from every staff address to /me', async ({
    browser,
  }) => {
    const staff = await openAs(browser, 'admin', '/me')
    await expect(staff.page).toHaveURL(/\/staff$/)
    await staff.context.close()

    const clinician = await openAs(browser, 'clinician', '/staff/seats')
    await expect(clinician.page).toHaveURL(/\/me$/)
    for (const path of [
      '/staff/clinicians',
      '/staff/clinicians/c-omar',
      '/staff/alerts',
      '/staff/packets?clinician=c-omar',
      '/staff/verification',
    ]) {
      await clinician.page.goto(path)
      await expect(clinician.page).toHaveURL(/\/me$/)
    }
    await clinician.context.close()
  })

  test('every staff address is turned back to sign-in when signed out', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    for (const path of [
      '/staff',
      '/staff/clinicians',
      '/staff/clinicians/c-dana',
      '/staff/verification',
      '/staff/alerts',
      '/staff/packets',
      '/staff/seats',
      '/me',
    ]) {
      await page.goto(path)
      await expect(page).toHaveURL(/\/login$/)
    }
    await context.close()
  })

  test('after signing in you return to the staff page you were after', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/staff/alerts')
    await expect(page).toHaveURL(/\/login$/)
    await page.getByLabel('Email').fill(EMAIL.admin)
    await page.getByLabel('Password').fill(PASSWORD)
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page).toHaveURL(/\/staff\/alerts$/)
    await context.close()
  })

  test('a deep link keeps its query string through sign-in', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/staff/packets?clinician=c-dana')
    await page.getByLabel('Email').fill(EMAIL.admin)
    await page.getByLabel('Password').fill(PASSWORD)
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page).toHaveURL(/\/staff\/packets\?clinician=c-dana$/)
    await context.close()
  })

  test('a clinician who follows a staff deep link lands on their own page, not the staff page', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/staff/clinicians')
    await page.getByLabel('Email').fill(EMAIL.clinician)
    await page.getByLabel('Password').fill(PASSWORD)
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page).toHaveURL(/\/me$/)
    await context.close()
  })
})

test.describe('forgot password', () => {
  test('says the same thing for any address, and does not echo which exist', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/login')
    await page.getByRole('link', { name: 'Forgot your password?' }).click()
    await expect(page.getByRole('heading', { name: 'Reset your password' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Send reset link' })).toBeDisabled()
    await page.getByLabel('Email').fill('nobody@nowhere.example')
    await page.getByRole('button', { name: 'Send reset link' }).click()
    await expect(page.getByRole('status')).toHaveText(
      'If that address belongs to an account, a reset link is on its way.',
    )
    await page.getByRole('link', { name: 'Back to sign in' }).click()
    await expect(page).toHaveURL(/\/login$/)
    await context.close()
  })

  test('a rate-limit answer is shown and the form can be tried again', async ({ browser }) => {
    const { page, context, scenario } = await startSession(browser)
    scenario.fail('POST', /password\/forgot/, 429, {
      title: 'Too many requests. Try again in a minute.',
      times: 1,
    })
    await page.goto('/forgot-password')
    await page.getByLabel('Email').fill('admin@test.com')
    await page.getByRole('button', { name: 'Send reset link' }).click()
    await expect(page.getByRole('alert')).toContainText('Too many requests')
    await page.getByRole('button', { name: 'Send reset link' }).click()
    await expect(page.getByRole('status')).toContainText('reset link is on its way')
    await context.close()
  })
})

test.describe('reset password', () => {
  test('a link with no token explains itself and offers a new one', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/reset-password')
    await expect(page.getByRole('alert')).toContainText('incomplete')
    await page.getByRole('link', { name: 'Request a new link' }).click()
    await expect(page).toHaveURL(/\/forgot-password$/)
    await context.close()
  })

  test('the two passwords must match before the button works, and the new password signs in', async ({
    browser,
  }) => {
    const { page, context, world } = await startSession(browser)
    world.setupLinks['good-token'] = EMAIL.viewer
    await page.goto(`/reset-password?token=good-token&email=${encodeURIComponent(EMAIL.viewer)}`)
    await expect(page.getByLabel('Email')).toHaveCount(0) // the link carries it
    await page.getByLabel('New password', { exact: true }).fill('a-new-password-9')
    await page.getByLabel('Repeat the new password').fill('a-different-one-9')
    await expect(page.getByText('The two passwords do not match.')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Change password' })).toBeDisabled()
    await page.getByLabel('Repeat the new password').fill('a-new-password-9')
    await expect(page.getByRole('button', { name: 'Change password' })).toBeEnabled()
    await page.getByRole('button', { name: 'Change password' }).click()
    await expect(page.getByRole('status')).toHaveText('Your password has been changed.')

    await page.getByRole('link', { name: 'Sign in' }).click()
    await login(page, 'viewer', PASSWORD) // the old one no longer works
    await expect(page.getByRole('alert')).toBeVisible()
    await login(page, 'viewer', 'a-new-password-9')
    await expect(page).toHaveURL(/\/staff$/)
    await context.close()
  })

  test('a link without an address asks for it', async ({ browser }) => {
    const { page, context, world } = await startSession(browser)
    world.setupLinks['no-email-token'] = EMAIL.viewer
    await page.goto('/reset-password?token=no-email-token')
    await page.getByLabel('Email').fill(EMAIL.viewer)
    await page.getByLabel('New password', { exact: true }).fill('another-pass-123')
    await page.getByLabel('Repeat the new password').fill('another-pass-123')
    await page.getByRole('button', { name: 'Change password' }).click()
    await expect(page.getByRole('status')).toHaveText('Your password has been changed.')
    await context.close()
  })

  test("the API's complaint about a weak password appears next to the field", async ({
    browser,
  }) => {
    const { page, context, scenario } = await startSession(browser)
    scenario.fail('POST', /password\/reset/, 422, {
      body: {
        title: 'Validation failed',
        status: 422,
        errors: { NewPassword: ['Use at least 10 characters, with a letter and a number.'] },
      },
      times: 1,
    })
    await page.goto('/reset-password?token=t&email=a@b.co')
    await page.getByLabel('New password', { exact: true }).fill('short')
    await page.getByLabel('Repeat the new password').fill('short')
    await page.getByRole('button', { name: 'Change password' }).click()
    await expect(
      page.getByText('Use at least 10 characters, with a letter and a number.').first(),
    ).toBeVisible()
    await expect(page.getByLabel('New password', { exact: true })).toHaveAttribute(
      'aria-invalid',
      'true',
    )
    await context.close()
  })

  test('an expired or used link says so, instead of the bare word "Unauthorized"', async ({
    browser,
  }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/reset-password?token=stale&email=a@b.co')
    await page.getByLabel('New password', { exact: true }).fill('a-valid-pass-123')
    await page.getByLabel('Repeat the new password').fill('a-valid-pass-123')
    await page.getByRole('button', { name: 'Change password' }).click()
    await expect(page.getByRole('alert')).toContainText(/expired|already been used|request a new/i)
    await context.close()
  })
})
