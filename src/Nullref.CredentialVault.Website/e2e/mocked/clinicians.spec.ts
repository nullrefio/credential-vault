import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'
import { settled } from './audit'

/** The Clinicians list, adding a clinician, and the clinician record page with its tabs, for each kind of seat. */

test.describe('clinician list', () => {
  test('lists everyone, linked to their record, with empty NPI shown as a dash', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await expect(page.getByRole('heading', { name: 'Clinicians' })).toBeVisible()
    await expect(page.getByRole('row')).toHaveCount(4) // header + 3
    const ines = page.getByRole('row', { name: /Ines Albrecht/ })
    await expect(ines).toContainText('—')
    await expect(ines).toContainText('Harbor Allied')
    await page.getByRole('link', { name: 'Omar Haddad' }).click()
    await expect(page).toHaveURL(/\/staff\/clinicians\/c-omar$/)
    await context.close()
  })

  test('search narrows by name, email and NPI; brand narrows by brand; the address holds the filters', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByPlaceholder('Name, NPI or email').fill('haddad')
    await expect(page.getByRole('row')).toHaveCount(2)
    await expect(page).toHaveURL(/search=haddad/)
    await page.getByPlaceholder('Name, NPI or email').fill('1912345670')
    await expect(page.getByRole('link', { name: 'Dana Reyes' })).toBeVisible()
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByPlaceholder('Name, NPI or email').fill('albrecht@example')
    await expect(page.getByRole('link', { name: 'Ines Albrecht' })).toBeVisible()
    await page.getByPlaceholder('Name, NPI or email').fill('')
    await page.getByLabel('Brand').selectOption({ label: 'Harbor Allied' })
    await expect(page.getByRole('row')).toHaveCount(2)
    await expect(page).toHaveURL(/brand=b-2/)

    // A reload keeps the filter.
    await page.reload()
    await expect(page.getByLabel('Brand')).toHaveValue('b-2')
    await expect(page.getByRole('link', { name: 'Ines Albrecht' })).toBeVisible()
    await context.close()
  })

  test('a search with no match says so and the list comes back when cleared', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByPlaceholder('Name, NPI or email').fill('zzzz')
    await expect(page.getByText('No clinicians match.')).toBeVisible()
    await page.getByPlaceholder('Name, NPI or email').fill('')
    await expect(page.getByRole('row')).toHaveCount(4)
    await context.close()
  })

  test('long lists page: 60 clinicians make three pages, Previous and Next walk them, and the page holds on reload', async ({
    browser,
  }) => {
    const session = await openAs(browser, 'admin', '/staff/clinicians', {})
    session.scenario.addClinicians(57) // 3 + 57 = 60
    await session.page.reload()
    const { page, context } = session
    await expect(page.getByText('Page 1 of 3')).toBeVisible()
    await expect(page.getByRole('row')).toHaveCount(26)
    await expect(page.getByRole('button', { name: 'Previous' })).toBeDisabled()
    await page.getByRole('button', { name: 'Next' }).click()
    await expect(page.getByText('Page 2 of 3')).toBeVisible()
    await expect(page).toHaveURL(/page=2/)
    await page.reload()
    await expect(page.getByText('Page 2 of 3')).toBeVisible()
    await page.getByRole('button', { name: 'Next' }).click()
    await expect(page.getByText('Page 3 of 3')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Next' })).toBeDisabled()
    // Filtering from page 3 goes back to page 1.
    await page.getByPlaceholder('Name, NPI or email').fill('Gen')
    await expect(page).not.toHaveURL(/page=3/)
    await context.close()
  })

  test('a page number past the end leaves you on an empty list with no way back except editing the address', async ({
    browser,
  }) => {
    const session = await openAs(browser, 'admin', '/staff/clinicians')
    session.scenario.addClinicians(57)
    await session.page.goto('/staff/clinicians?page=99')
    await expect(session.page.getByRole('button', { name: /Previous|First|Back/ })).toBeVisible()
    await session.context.close()
  })

  test('a nonsense page number in the address does not break the screen', async ({ browser }) => {
    const { page, context, problems } = await openAs(browser, 'admin', '/staff/clinicians?page=abc')
    await expect(page.getByRole('row')).toHaveCount(4)
    await page.goto('/staff/clinicians?page=-1')
    await settled(page)
    // Either the list shows or a readable error does; never a blank page or an uncaught exception.
    await expect(page.getByRole('heading', { name: 'Clinicians' })).toBeVisible()
    expect(problems).toEqual([])
    await context.close()
  })

  test('typing a name sends one request per keystroke', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians')
    await settled(page)
    const before = scenario.count('GET', /^clinician$/)
    await page.getByPlaceholder('Name, NPI or email').pressSequentially('haddad', { delay: 20 })
    await settled(page)
    expect(scenario.count('GET', /^clinician$/) - before).toBeLessThanOrEqual(2)
    await context.close()
  })

  test('a failed load shows the reason with a way to retry, and retry works', async ({
    browser,
  }) => {
    const session = await openAs(browser, 'admin', '/staff')
    session.scenario.fail('GET', /^clinician$/, 500, {
      title: 'The clinician list is unavailable.',
      times: 3,
    })
    await session.page
      .getByRole('navigation', { name: 'Main' })
      .getByRole('link', { name: 'Clinicians' })
      .click()
    await expect(session.page.getByRole('alert')).toContainText(
      'The clinician list is unavailable.',
    )
    await session.page.getByRole('button', { name: 'Try again' }).click()
    await expect(session.page.getByRole('link', { name: 'Dana Reyes' })).toBeVisible()
    await session.context.close()
  })

  test('an inactive clinician has no way to be listed', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await expect(page.getByLabel(/inactive|show all|include/i)).toBeVisible()
    await context.close()
  })
})

test.describe('add a clinician', () => {
  test('who may: Admin and Recruiter and Credentialer see the button; Viewer does not', async ({
    browser,
  }) => {
    for (const [seat, sees] of [
      ['admin', true],
      ['credentialer', true],
      ['recruiter', true],
      ['viewer', false],
    ] as const) {
      const { page, context } = await openAs(browser, seat, '/staff/clinicians')
      await expect(page.getByRole('heading', { name: 'Clinicians' })).toBeVisible()
      await expect(page.getByRole('button', { name: 'Add a clinician' })).toHaveCount(sees ? 1 : 0)
      await context.close()
    }
  })

  test('adding one makes them appear in the list, with the first brand when none is chosen', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'recruiter', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog', { name: 'Add a clinician' })
    await expect(dialog.getByRole('button', { name: 'Add clinician' })).toBeDisabled()
    await dialog.getByLabel('First name').fill('Priya')
    await dialog.getByLabel('Last name').fill('Anders')
    await dialog.getByLabel('Profession').fill('Respiratory Therapist')
    await dialog.getByLabel('Email').fill('priya.anders@example.com')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(dialog).toHaveCount(0)
    await expect(page.getByRole('link', { name: 'Priya Anders' })).toBeVisible()
    await expect(page.getByRole('row', { name: /Priya Anders/ })).toContainText(
      'Northline Staffing',
    )
    await context.close()
  })

  test('a chosen brand is respected', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Email').fill('harbor.person@example.com')
    await dialog.getByLabel('Brand').selectOption({ label: 'Harbor Allied' })
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(page.getByRole('row', { name: /harbor\.person/ })).toContainText('Harbor Allied')
    await context.close()
  })

  test("the API's field complaints show beside the fields, the dialog stays open, and fixing them lets it through", async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('NPI').fill('12345')
    await dialog.getByLabel('Email').fill('not-an-email')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(
      dialog.locator('.field .error', { hasText: 'An NPI is exactly 10 digits.' }),
    ).toBeVisible()
    await expect(
      dialog.locator('.field .error', { hasText: 'Enter a valid email address.' }),
    ).toBeVisible()
    await expect(dialog.getByLabel('NPI')).toHaveAttribute('aria-invalid', 'true')
    await dialog.getByLabel('NPI').fill('1234567890')
    await dialog.getByLabel('Email').fill('fixed@example.com')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(dialog).toHaveCount(0)
    await context.close()
  })

  test('a duplicate email is refused with the reason, and Cancel leaves nothing behind', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Email').fill('dana.reyes@example.com')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(dialog.getByRole('alert')).toContainText('already exists')
    await dialog.getByRole('button', { name: 'Cancel' }).click()
    await expect(dialog).toHaveCount(0)
    await expect(page.getByRole('row')).toHaveCount(4)
    await context.close()
  })

  test('a typed-in NPI is limited to ten characters', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    await page.getByRole('dialog').getByLabel('NPI').fill('123456789012345')
    await expect(page.getByRole('dialog').getByLabel('NPI')).toHaveValue('1234567890')
    await context.close()
  })

  test('a server fault is shown and the typed values are still there to resend', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians')
    scenario.fail('POST', /^clinician$/, 500, { title: 'Could not save the clinician.', times: 1 })
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Email').fill('keeps.values@example.com')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(dialog.getByRole('alert')).toContainText('Could not save')
    await expect(dialog.getByLabel('Email')).toHaveValue('keeps.values@example.com')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(dialog).toHaveCount(0)
    await context.close()
  })

  test('a double click on Add sends one request, and the dialog closes', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians')
    scenario.slow('POST', /^clinician$/, 300)
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Email').fill('double@example.com')
    await dialog.getByRole('button', { name: 'Add clinician' }).dblclick()
    await expect(dialog).toHaveCount(0)
    expect(scenario.count('POST', /^clinician$/)).toBe(1)
    await context.close()
  })

  test("a field's complaint is shown once, not again in a banner under the form", async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Email').fill('not-an-email')
    await dialog.getByRole('button', { name: 'Add clinician' }).click()
    await expect(dialog.getByText('Enter a valid email address.')).toHaveCount(1)
    await context.close()
  })

  test('a clinician added with only an email still has a readable name in the list', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians')
    await page.getByRole('button', { name: 'Add a clinician' }).click()
    await page.getByRole('dialog').getByLabel('Email').fill('only.email@example.com')
    await page.getByRole('dialog').getByRole('button', { name: 'Add clinician' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(0)
    const row = page.getByRole('row', { name: /only\.email/ })
    await expect(row.getByRole('link')).toHaveText(/\S/)
    await context.close()
  })
})

test.describe('clinician record', () => {
  test('shows who they are, with every tab a seat may use and the Credentials tab first', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await expect(page.getByRole('heading', { name: 'Dana Reyes' })).toBeVisible()
    await expect(page.getByText('Registered Nurse')).toBeVisible()
    await expect(page.getByText('1912345670')).toBeVisible()
    await expect(page.getByText('dana.reyes@example.com')).toBeVisible()
    await expect(page.getByRole('tab')).toHaveText([
      'Credentials',
      'Health & screening',
      'Exclusion checks',
      'Documents',
      'References',
      'Assignments',
      'Checklists',
      'Packets',
      'Messages',
    ])
    await expect(page.getByRole('tab', { name: 'Credentials' })).toHaveAttribute(
      'aria-selected',
      'true',
    )
    await expect(page.getByRole('link', { name: '← Clinicians' })).toBeVisible()
    await context.close()
  })

  test('every tab loads its own table or empty state', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    await expect(page.getByRole('heading', { name: 'Credentials' })).toBeVisible()
    await page.getByRole('tab', { name: 'Exclusion checks' }).click()
    await expect(page.getByText('No exclusion check has run yet.')).toBeVisible()
    await page.getByRole('tab', { name: 'Documents' }).click()
    await expect(page.getByText('No documents uploaded.')).toBeVisible()
    await page.getByRole('tab', { name: 'References' }).click()
    await expect(page.getByText('No references requested.')).toBeVisible()
    await page.getByRole('tab', { name: 'Packets' }).click()
    await expect(page.getByText('No packets have been shared.')).toBeVisible()
    await context.close()
  })

  test('a clinician with no NPI says "not on file"', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-ines')
    await expect(page.getByText('not on file')).toBeVisible()
    await context.close()
  })

  test('an unknown clinician shows a not-found message with a retry, not a blank page', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/does-not-exist')
    await expect(page.getByRole('alert')).toContainText(/not found/i)
    await context.close()
  })

  test('tabs can be reached by keyboard', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page.getByRole('tab', { name: 'Credentials' }).focus()
    await page.keyboard.press('Enter')
    await page.keyboard.press('ArrowRight')
    await page.keyboard.press('ArrowRight')
    await expect(page.getByRole('tab', { name: 'Exclusion checks' })).toBeFocused()
    await expect(page.getByRole('heading', { name: 'Exclusion checks' })).toBeVisible()
    await context.close()
  })

  test('arrow keys move between tabs, as a tablist is expected to', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page.getByRole('tab', { name: 'Credentials' }).focus()
    await page.keyboard.press('ArrowRight')
    await expect(page.getByRole('tab', { name: 'Health & screening' })).toBeFocused()
    await context.close()
  })

  test('the selected tab is forgotten on reload and not in the address, so a link cannot point at a tab', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page.getByRole('tab', { name: 'Documents' }).click()
    await page.reload()
    await expect(page.getByRole('tab', { name: 'Documents' })).toHaveAttribute(
      'aria-selected',
      'true',
    )
    await context.close()
  })

  test('a viewer sees all nine tabs, read-only', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await expect(page.getByRole('tab')).toHaveCount(9)
    await context.close()
  })
})
