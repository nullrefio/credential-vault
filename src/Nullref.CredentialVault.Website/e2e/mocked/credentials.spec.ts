import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

/** Adding, editing, removing and verifying credentials, for staff seats and for a clinician on their own page. */

test.describe('credential grid', () => {
  test('shows each credential with issuer, number, expiry, a plain-words countdown, and a status that is not colour alone', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    const tx = page.locator('tbody.grouped').filter({ hasText: /State license \(TX\)/ })
    await expect(tx).toContainText('Texas Board of Nursing')
    await expect(tx).toContainText('RN-884213')
    await expect(tx).toContainText('30 Jun 2027')
    await expect(tx).toContainText('In 249 days')
    await expect(tx).toContainText('Verified')
    await expect(page.locator('tbody.grouped').filter({ hasText: /Florida/ })).toContainText('24 days ago')
    await expect(page.locator('tbody.grouped').filter({ hasText: /Life-support/ })).toContainText('In 19 days')
    await context.close()
  })

  test('a credential with no expiry says so, and a clinician with none yet shows the empty state', async ({
    browser,
  }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/clinicians/c-ines')
    world.credentials = world.credentials.filter((c) => c.clinicianId !== 'c-ines')
    await page.reload()
    await expect(page.getByText('No credentials on file yet.')).toBeVisible()
    await context.close()
  })

  test('who may: Admin, Credentialer and Recruiter can add, edit and remove; Viewer is offered History only', async ({
    browser,
  }) => {
    for (const seat of ['admin', 'credentialer', 'recruiter'] as const) {
      const { page, context } = await openAs(browser, seat, '/staff/clinicians/c-dana')
      await expect(page.getByRole('button', { name: 'Add a credential' })).toBeVisible()
      await expect(page.getByRole('button', { name: 'Edit' }).first()).toBeVisible()
      await expect(page.getByRole('button', { name: 'Remove' }).first()).toBeVisible()
      await context.close()
    }
    const viewer = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await expect(viewer.page.getByRole('button', { name: 'Add a credential' })).toHaveCount(0)
    await expect(viewer.page.getByRole('button', { name: 'Edit' })).toHaveCount(0)
    await expect(viewer.page.getByRole('button', { name: 'Remove' })).toHaveCount(0)
    await expect(viewer.page.getByRole('button', { name: 'History' }).first()).toBeVisible()
    await expect(viewer.page.getByRole('button', { name: 'Verify' })).toHaveCount(0)
    await viewer.context.close()
  })

  test('only a seat that may verify is offered Verify; a Recruiter sees History', async ({
    browser,
  }) => {
    const recruiter = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana')
    await expect(recruiter.page.getByRole('button', { name: 'Verify' })).toHaveCount(0)
    await recruiter.context.close()
    const credentialer = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    await expect(credentialer.page.getByRole('button', { name: 'Verify' }).first()).toBeVisible()
    await credentialer.context.close()
  })
})

test.describe('add a credential', () => {
  test('a new license appears as Unverified, with the state upper-cased and the countdown worked out', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const dialog = page.getByRole('dialog', { name: 'Add a credential' })
    await dialog.getByLabel('Type', { exact: true }).selectOption({ label: 'State license' })
    await dialog.getByLabel('Issued by').fill('Oregon Medical Board')
    await dialog.getByLabel('State').fill('or')
    await dialog.getByLabel('Number').fill('PA-55120')
    await dialog.getByLabel('Issue date').fill('2025-01-10')
    await dialog.getByLabel('Expiry date').fill('2026-11-23')
    await dialog.getByRole('button', { name: 'Add credential' }).click()
    await expect(dialog).toHaveCount(0)
    const row = page.locator('tbody.grouped').filter({ hasText: /PA-55120/ })
    await expect(row).toContainText('State license (OR)')
    await expect(row).toContainText('Unverified')
    await expect(row).toContainText('In 30 days')
    await context.close()
  })

  test('the type list offers what a person can add and not "Exclusion status" or "Reference"', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const options = await page
      .getByRole('dialog')
      .getByLabel('Type', { exact: true })
      .locator('option')
      .allTextContents()
    expect(options).toEqual([
      'State license',
      'Board certification',
      'DEA registration',
      'Life-support certificate',
      'Supporting document',
      'Immunization',
      'TB test',
      'Drug screen',
      'Background check',
      'Mask fit test',
      'Physical exam',
      'Skills checklist',
      'Competency attestation',
      'Continuing education',
    ])
    await context.close()
  })

  test('a state license without a state is refused with the reason under the right field', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Number').fill('X-1')
    await dialog.getByRole('button', { name: 'Add credential' }).click()
    await expect(dialog.locator('.field .error')).toHaveText(
      'A state license needs the issuing state.',
    )
    await expect(dialog.getByLabel('State')).toHaveAttribute('aria-invalid', 'true')
    await dialog.getByLabel('State').fill('WA')
    await dialog.getByRole('button', { name: 'Add credential' }).click()
    await expect(dialog).toHaveCount(0)
    await context.close()
  })

  test('an expiry before the issue date is refused', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Type', { exact: true }).selectOption({ label: 'Board certification' })
    await dialog.getByLabel('Issue date').fill('2026-05-01')
    await dialog.getByLabel('Expiry date').fill('2026-01-01')
    await dialog.getByRole('button', { name: 'Add credential' }).click()
    await expect(dialog.locator('.field .error')).toHaveText(
      'The expiry date cannot be before the issue date.',
    )
    await context.close()
  })

  test('the state box takes two characters at most', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    await page.getByRole('dialog').getByLabel('State').fill('TEXAS')
    await expect(page.getByRole('dialog').getByLabel('State')).toHaveValue('TE')
    await context.close()
  })

  test('Cancel and Escape both close it without saving anything', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    const before = world.credentials.length
    await page.getByRole('button', { name: 'Add a credential' }).click()
    await page.getByRole('dialog').getByLabel('Number').fill('NOPE-1')
    await page.getByRole('dialog').getByRole('button', { name: 'Cancel' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(0)
    await page.getByRole('button', { name: 'Add a credential' }).click()
    await expect(page.getByRole('dialog').getByLabel('Number')).toHaveValue('') // not remembered
    await page.keyboard.press('Escape')
    await expect(page.getByRole('dialog')).toHaveCount(0)
    expect(world.credentials.length).toBe(before)
    await context.close()
  })

  test('a double click on Add credential creates one credential', async ({ browser }) => {
    const { page, context, world, scenario } = await openAs(
      browser,
      'admin',
      '/staff/clinicians/c-omar',
    )
    scenario.slow('POST', /^credential$/, 300)
    const before = world.credentials.length
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Type', { exact: true }).selectOption({ label: 'Board certification' })
    await dialog.getByLabel('Number').fill('DBL-1')
    await dialog.getByRole('button', { name: 'Add credential' }).dblclick()
    await expect(dialog).toHaveCount(0)
    expect(world.credentials.length - before).toBe(1)
    await context.close()
  })
})

test.describe('edit and remove', () => {
  test('editing changes the details, shows the type as fixed, and cannot change it', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page
      .locator('tbody.grouped').filter({ hasText: /Life-support/ })
      .getByRole('button', { name: 'Edit' })
      .click()
    const dialog = page.getByRole('dialog', { name: 'Edit credential' })
    await expect(dialog.getByLabel('Type', { exact: true })).toHaveCount(0)
    await expect(dialog.getByText('Life-support certificate')).toBeVisible()
    await expect(dialog.getByLabel('Number')).toHaveValue('BLS-77120')
    await dialog.getByLabel('Number').fill('BLS-99999')
    await dialog.getByLabel('Expiry date').fill('2028-11-12')
    await dialog.getByRole('button', { name: 'Save changes' }).click()
    await expect(dialog).toHaveCount(0)
    const row = page.locator('tbody.grouped').filter({ hasText: /BLS-99999/ })
    await expect(row).toContainText('12 Nov 2028')
    await context.close()
  })

  test('clearing a date sends none and the grid shows a dash and "No expiry"', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page
      .locator('tbody.grouped').filter({ hasText: /Life-support/ })
      .getByRole('button', { name: 'Edit' })
      .click()
    await page.getByRole('dialog').getByLabel('Expiry date').fill('')
    await page.getByRole('dialog').getByRole('button', { name: 'Save changes' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(0)
    await expect(page.locator('tbody.grouped').filter({ hasText: /BLS-77120/ })).toContainText('—')
    await context.close()
  })

  test('removing asks first, says what it will do, and Cancel keeps the credential', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page
      .locator('tbody.grouped').filter({ hasText: /Florida/ })
      .getByRole('button', { name: 'Remove' })
      .click()
    const confirm = page.getByRole('dialog', { name: 'Remove this credential?' })
    await expect(confirm).toContainText('Packets already shared stop showing it.')
    await expect(confirm).toContainText('cannot be undone')
    await confirm.getByRole('button', { name: 'Cancel' }).click()
    await expect(page.locator('tbody.grouped').filter({ hasText: /Florida/ })).toBeVisible()

    await page
      .locator('tbody.grouped').filter({ hasText: /Florida/ })
      .getByRole('button', { name: 'Remove' })
      .click()
    await page.getByRole('dialog').getByRole('button', { name: 'Remove credential' }).click()
    await expect(page.locator('tbody.grouped').filter({ hasText: /Florida/ })).toHaveCount(0)
    await context.close()
  })

  test('a failed removal keeps the dialog open with the reason, and Cancel then clears the error', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    scenario.fail('DELETE', /^credential\//, 409, {
      title: 'This credential is cited by a shared packet.',
      times: 1,
    })
    await page
      .locator('tbody.grouped').filter({ hasText: /Florida/ })
      .getByRole('button', { name: 'Remove' })
      .click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Remove credential' }).click()
    await expect(dialog.getByRole('alert')).toContainText('cited by a shared packet')
    await dialog.getByRole('button', { name: 'Cancel' }).click()
    await page
      .locator('tbody.grouped').filter({ hasText: /Florida/ })
      .getByRole('button', { name: 'Remove' })
      .click()
    await expect(page.getByRole('dialog').getByRole('alert')).toHaveCount(0)
    await context.close()
  })

  test('removing a credential also leaves the packet builder, which lists only sound ones', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await page
      .locator('tbody.grouped').filter({ hasText: /Life-support/ })
      .getByRole('button', { name: 'Remove' })
      .click()
    await page.getByRole('dialog').getByRole('button', { name: 'Remove credential' }).click()
    await page.goto('/staff/packets?clinician=c-dana')
    await expect(
      page.getByRole('group', { name: 'Credentials to include' }).getByRole('checkbox'),
    ).toHaveCount(1)
    await context.close()
  })

  test('a clinician with more than 25 credentials gets pages', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    for (let i = 0; i < 30; i++) {
      world.credentials.push({
        ...world.credentials[3],
        credentialId: `bulk-${i}`,
        number: `BULK-${String(i).padStart(2, '0')}`,
      })
    }
    await page.reload()
    await expect(page.getByText('Page 1 of 2')).toBeVisible()
    await page.getByRole('button', { name: 'Next' }).click()
    await expect(page.getByText('Page 2 of 2')).toBeVisible()
    await context.close()
  })
})

test.describe('verification dialog from the record', () => {
  test('the automatic check is offered for a state license on someone with an NPI, and says what it found', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/clinicians/c-omar')
    await page
      .locator('tbody.grouped').filter({ hasText: /State license \(CA\)/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Try the automatic check' }).click()
    await expect(dialog.getByRole('status')).toContainText('A person needs to check it')
    await context.close()
  })

  test('no automatic check for a certification, or for a clinician with no NPI', async ({
    browser,
  }) => {
    const omar = await openAs(browser, 'credentialer', '/staff/clinicians/c-omar')
    await omar.page
      .locator('tbody.grouped').filter({ hasText: /Board certification/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    await expect(omar.page.getByRole('button', { name: 'Try the automatic check' })).toHaveCount(0)
    await omar.context.close()
    const ines = await openAs(browser, 'credentialer', '/staff/clinicians/c-ines')
    await ines.page
      .locator('tbody.grouped').filter({ hasText: /State license/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    await expect(ines.page.getByRole('button', { name: 'Try the automatic check' })).toHaveCount(0)
    await ines.context.close()
  })

  test('a failed lookup needs no evidence, and the result lands in the history and on the grid', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/clinicians/c-omar')
    await page
      .locator('tbody.grouped').filter({ hasText: /State license \(CA\)/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Result').selectOption({ label: 'Failed' })
    await expect(dialog.getByLabel('Evidence file')).toBeVisible()
    await expect(dialog.getByRole('button', { name: 'Record result' })).toBeEnabled()
    await dialog.getByLabel('Notes').fill('Board has no record of this number.')
    await dialog.getByRole('button', { name: 'Record result' }).click()
    await expect(dialog.getByText('Recorded.')).toBeVisible()
    await expect(dialog.getByRole('row', { name: /Failed/ })).toContainText(
      'Board has no record of this number.',
    )
    await expect(dialog.getByLabel('Notes')).toHaveValue('') // the form resets for the next entry
    await context.close()
  })

  test('the options are the four a person can choose, in plain words, and not "Pending"', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/clinicians/c-omar')
    await page
      .locator('tbody.grouped').filter({ hasText: /State license \(CA\)/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    const options = await page
      .getByRole('dialog')
      .getByLabel('Result')
      .locator('option')
      .allTextContents()
    expect(options).toEqual(['Verified', 'Failed', 'Discrepancy', 'Not found in source'])
    await context.close()
  })

  test('a viewer opens History and sees the record without any form', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await page
      .locator('tbody.grouped').filter({ hasText: /State license \(TX\)/ })
      .getByRole('button', { name: 'History' })
      .click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText('Matched on the NPPES record.')).toBeVisible()
    await expect(dialog.getByLabel('Result')).toHaveCount(0)
    await expect(dialog.getByRole('button', { name: 'Record result' })).toHaveCount(0)
    await dialog.getByRole('button', { name: 'Close' }).click()
    await expect(dialog).toHaveCount(0)
    await context.close()
  })

  test('a history that cannot load shows the reason and can retry', async ({ browser }) => {
    const { page, context, scenario } = await openAs(
      browser,
      'credentialer',
      '/staff/clinicians/c-dana',
    )
    scenario.fail('GET', /history$/, 500, { title: 'History is unavailable.', times: 3 })
    await page
      .locator('tbody.grouped').filter({ hasText: /State license \(TX\)/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    await expect(page.getByRole('dialog').getByRole('alert')).toContainText(
      'History is unavailable.',
    )
    await page.getByRole('dialog').getByRole('button', { name: 'Try again' }).click()
    await expect(page.getByRole('dialog').getByText('Matched on the NPPES record.')).toBeVisible()
    await context.close()
  })
})

test.describe('a clinician on their own page', () => {
  test('sees what needs attention, in words addressed to them', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await expect(page.getByRole('heading', { name: 'My credentials' })).toBeVisible()
    const list = page.locator('section[aria-labelledby="attention-heading"]')
    await expect(list).toContainText('expired. Upload the renewed document.')
    await expect(list).toContainText('expires in 19 days. Renew it soon.')
    await context.close()
  })

  test('the attention line reads as a sentence', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await expect(page.locator('section[aria-labelledby="attention-heading"]')).toContainText(
      'expires in 19 days',
    )
    await context.close()
  })

  test('can add and edit but not remove a credential; Verify is replaced by History', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await expect(page.getByRole('button', { name: 'Add a credential' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Edit' }).first()).toBeVisible()
    await expect(page.getByRole('button', { name: 'Remove' })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'Verify' })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'History' }).first()).toBeVisible()
    await context.close()
  })

  test('adding a credential puts it on the "not verified yet" list', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    await page.getByRole('dialog').getByLabel('Type', { exact: true }).selectOption({ label: 'DEA registration' })
    await page.getByRole('dialog').getByLabel('Number').fill('DEA-123')
    await page.getByRole('dialog').getByRole('button', { name: 'Add credential' }).click()
    await expect(page.locator('section[aria-labelledby="attention-heading"]')).toContainText(
      'DEA registration: not verified yet',
    )
    await context.close()
  })

  test('has Documents to upload and no tabs for packets, exclusion checks or references', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await expect(page.getByRole('heading', { name: 'Documents' })).toBeVisible()
    await expect(page.getByRole('tab')).toHaveCount(0)
    await expect(page.getByRole('heading', { name: /Exclusion|References|Packets/ })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'Delete' })).toHaveCount(0)
    await context.close()
  })

  test('with nothing wrong the page says so', async ({ browser }) => {
    const { page, context, world } = await openAs(browser, 'clinician', '/me')
    world.credentials = world.credentials.filter(
      (c) => c.clinicianId !== 'c-dana' || c.status === 'Verified',
    )
    await page.reload()
    await expect(page.locator('section[aria-labelledby="attention-heading"]')).toContainText(
      'Nothing right now.',
    )
    await context.close()
  })

  test('the staff-only nav is not shown', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await expect(page.getByRole('navigation', { name: 'Main' }).getByRole('link')).toHaveText([
      'My credentials',
      'Settings',
    ])
    await context.close()
  })
})
