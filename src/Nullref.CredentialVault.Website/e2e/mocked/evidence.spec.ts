import { expect, test, type Page } from '@playwright/test'
import { openAs, startSession } from './fixtures'

/** The Documents, Exclusion checks and References tabs, and the referee's own form. */

const tab = (page: Page, name: string) => page.getByRole('tab', { name }).click()

test.describe('documents', () => {
  test('lists the files with size and upload time, newest data shown plainly', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    const row = page.getByRole('row', { name: /tx-board-lookup\.png/ })
    await expect(row).toContainText('178.1 KB')
    await expect(row).toContainText('2 Oct 2026, 06:12')
    await context.close()
  })

  test('uploading a PDF adds it to the list, and the same file is then offered as evidence in a verification', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/clinicians/c-omar')
    await tab(page, 'Documents')
    await page.locator('input[type=file]').setInputFiles({
      name: 'ca-board.pdf',
      mimeType: 'application/pdf',
      buffer: Buffer.from('%PDF-1.4 test'),
    })
    await expect(page.getByRole('row', { name: /ca-board\.pdf/ })).toBeVisible()
    await tab(page, 'Credentials')
    await page
      .locator('tbody.grouped').filter({ hasText: /State license \(CA\)/ })
      .getByRole('button', { name: 'Verify' })
      .click()
    await expect(
      page
        .getByRole('dialog')
        .getByLabel('Evidence file (required)')
        .locator('option', { hasText: 'ca-board.pdf' }),
    ).toHaveCount(1)
    await context.close()
  })

  test('the picker only accepts documents and images, and the page says which', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    await expect(page.locator('input[type=file]')).toHaveAttribute(
      'accept',
      '.pdf,.png,.jpg,.jpeg,.webp',
    )
    await expect(page.getByText('PDF or image.')).toBeVisible()
    await context.close()
  })

  test('a file the server refuses (wrong type, too big) shows why and leaves the list as it was', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    await page.locator('input[type=file]').setInputFiles({
      name: 'malware.exe',
      mimeType: 'application/octet-stream',
      buffer: Buffer.from('MZ'),
    })
    await expect(page.getByRole('alert')).toContainText('Only PDF, PNG, JPEG or WebP')
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.locator('input[type=file]').setInputFiles({
      name: 'huge.pdf',
      mimeType: 'application/pdf',
      buffer: Buffer.alloc(5_100_000, 1),
    })
    await expect(page.getByRole('alert')).toContainText('larger than the 5 MB limit')
    await context.close()
  })

  test('the same file can be picked again after a failure', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    scenario.fail('POST', /^credential-document$/, 500, { title: 'Storage is full.', times: 1 })
    const file = {
      name: 'retry.pdf',
      mimeType: 'application/pdf',
      buffer: Buffer.from('%PDF-1.4 retry'),
    }
    await page.locator('input[type=file]').setInputFiles(file)
    await expect(page.getByRole('alert')).toContainText('Storage is full.')
    await page.locator('input[type=file]').setInputFiles(file)
    await expect(page.getByRole('row', { name: /retry\.pdf/ })).toBeVisible()
    await context.close()
  })

  test('Download saves the file under its own name', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    const [download] = await Promise.all([
      page.waitForEvent('download'),
      page.getByRole('button', { name: 'Download' }).click(),
    ])
    expect(download.suggestedFilename()).toBe('tx-board-lookup.png')
    await context.close()
  })

  test('a download that fails shows the reason', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    scenario.fail('GET', /content$/, 404, { title: 'The file is missing from storage.' })
    await page.getByRole('button', { name: 'Download' }).click()
    await expect(page.getByRole('alert')).toContainText('missing from storage')
    await context.close()
  })

  test('deleting names the file and the consequence, Cancel keeps it, and Delete removes it', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    await page.getByRole('button', { name: 'Delete' }).click()
    const dialog = page.getByRole('dialog', { name: 'Delete this file?' })
    await expect(dialog).toContainText('"tx-board-lookup.png" is removed from storage')
    await dialog.getByRole('button', { name: 'Cancel' }).click()
    await expect(page.getByRole('row', { name: /tx-board-lookup/ })).toBeVisible()
    await page.getByRole('button', { name: 'Delete' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Delete file' }).click()
    await expect(page.getByText('No documents uploaded.')).toBeVisible()
    await context.close()
  })

  test('who may: a viewer sees the list and Download only; a recruiter can upload and delete', async ({
    browser,
  }) => {
    const viewer = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await tab(viewer.page, 'Documents')
    await expect(viewer.page.locator('input[type=file]')).toHaveCount(0)
    await expect(viewer.page.getByRole('button', { name: 'Delete' })).toHaveCount(0)
    await expect(viewer.page.getByRole('button', { name: 'Download' })).toBeVisible()
    await viewer.context.close()
    const recruiter = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana')
    await tab(recruiter.page, 'Documents')
    await expect(recruiter.page.locator('input[type=file]')).toHaveCount(1)
    await expect(recruiter.page.getByRole('button', { name: 'Delete' })).toBeVisible()
    await recruiter.context.close()
  })

  test('a clinician uploads from their own page and cannot delete', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'clinician', '/me')
    await page.locator('input[type=file]').setInputFiles({
      name: 'renewal.pdf',
      mimeType: 'application/pdf',
      buffer: Buffer.from('%PDF-1.4 renewal'),
    })
    await expect(page.getByRole('row', { name: /renewal\.pdf/ })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Delete' })).toHaveCount(0)
    await context.close()
  })

  test('the upload control can be reached and used from the keyboard', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'Documents')
    await page.getByRole('heading', { name: 'Documents' }).click()
    const button = page.getByRole('button', { name: 'Upload a file' })
    await button.focus()
    const chooser = page.waitForEvent('filechooser')
    await page.keyboard.press('Enter')
    await chooser
    await context.close()
  })
})

test.describe('exclusion checks', () => {
  test('shows each list with a result word and glyph, the source and the time', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-ines')
    await tab(page, 'Exclusion checks')
    const row = page.getByRole('row', { name: /OIG LEIE/ })
    await expect(row).toContainText('Listed')
    await expect(row).toContainText('Exclusion lists (NpiData)')
    await expect(row).toContainText('20 Oct 2026, 03:00')
    await context.close()
  })

  test('running the check adds a row per list and raises no false alarm for a clear result', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'recruiter', '/staff/clinicians/c-omar')
    await tab(page, 'Exclusion checks')
    await page.getByRole('button', { name: 'Run exclusion check' }).click()
    await expect(page.getByRole('row', { name: /OIG LEIE/ })).toContainText('Clear')
    await expect(page.getByRole('row', { name: /SAM\.gov/ })).toContainText('Clear')
    await expect(page.getByText('listed on at least one exclusion list')).toHaveCount(0)
    await context.close()
  })

  test('a hit is announced loudly', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    scenario.exclusionListed = true
    await tab(page, 'Exclusion checks')
    await page.getByRole('button', { name: 'Run exclusion check' }).click()
    await expect(
      page.getByRole('alert').filter({ hasText: 'listed on at least one exclusion list' }),
    ).toBeVisible()
    await expect(page.getByRole('row', { name: /SAM\.gov/ }).first()).toContainText('Listed')
    await context.close()
  })

  test('an unreachable data service says a person must review, and is not shown as Clear', async ({
    browser,
  }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians/c-omar')
    scenario.exclusionUnavailable = true
    await tab(page, 'Exclusion checks')
    await page.getByRole('button', { name: 'Run exclusion check' }).click()
    await expect(
      page.getByRole('status').filter({ hasText: 'could not be reached' }),
    ).toContainText('manual review')
    await expect(page.getByText('Clear')).toHaveCount(0)
    await context.close()
  })

  test('without an NPI the automatic run is off and the page explains how to proceed', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-ines')
    await tab(page, 'Exclusion checks')
    await expect(page.getByRole('button', { name: 'Run exclusion check' })).toBeDisabled()
    await expect(
      page.getByText('No NPI on file, so the lists cannot be searched automatically.'),
    ).toBeVisible()
    await context.close()
  })

  test("a manual result needs a file as evidence, and then appears as a person's check", async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-ines')
    await tab(page, 'Documents')
    await page
      .locator('input[type=file]')
      .setInputFiles({ name: 'sam-search.png', mimeType: 'image/png', buffer: Buffer.from('png') })
    await expect(page.getByRole('row', { name: /sam-search\.png/ })).toBeVisible()
    await tab(page, 'Exclusion checks')
    await page.getByRole('button', { name: 'Record a manual result' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('List').selectOption('SAM.gov')
    await expect(dialog.getByRole('button', { name: 'Record result' })).toBeDisabled()
    await dialog.getByLabel('Evidence file (required)').selectOption({ label: 'sam-search.png' })
    await dialog.getByLabel('Detail').fill('Searched by name and date of birth; no match.')
    await dialog.getByRole('button', { name: 'Record result' }).click()
    await expect(dialog).toHaveCount(0)
    const row = page.getByRole('row', { name: /SAM\.gov/ })
    await expect(row).toContainText('Clear')
    await expect(row).toContainText('Checked by a person')
    await expect(row).toContainText('no match')
    await context.close()
  })

  test('who may: a viewer sees no buttons; a recruiter can run but not record by hand', async ({
    browser,
  }) => {
    const viewer = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await tab(viewer.page, 'Exclusion checks')
    await expect(
      viewer.page.getByRole('button', { name: /Run exclusion|Record a manual/ }),
    ).toHaveCount(0)
    await viewer.context.close()
    const recruiter = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana')
    await tab(recruiter.page, 'Exclusion checks')
    await expect(recruiter.page.getByRole('button', { name: 'Run exclusion check' })).toBeEnabled()
    await expect(
      recruiter.page.getByRole('button', { name: 'Record a manual result' }),
    ).toHaveCount(0)
    await recruiter.context.close()
  })

  test('a failed run shows the reason and leaves the button usable', async ({ browser }) => {
    const { page, context, scenario } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    scenario.fail('POST', /run$/, 502, {
      title: 'The exclusion service returned an error.',
      times: 1,
    })
    await tab(page, 'Exclusion checks')
    await page.getByRole('button', { name: 'Run exclusion check' }).click()
    await expect(page.getByRole('alert')).toContainText('exclusion service returned an error')
    await expect(page.getByRole('button', { name: 'Run exclusion check' })).toBeEnabled()
    await context.close()
  })
})

test.describe('references (staff side)', () => {
  test('shows the referee, status, and the answer they gave', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'admin', '/staff/clinicians/c-dana')
    await tab(page, 'References')
    const row = page.getByRole('row', { name: /Helen Park/ })
    await expect(row).toContainText('helen.park@example.org')
    await expect(row).toContainText('Received')
    await expect(row).toContainText('5/5 · would recommend')
    await expect(row).toContainText('Charge physician, 3 years')
    await expect(row).toContainText('Calm under pressure')
    await context.close()
  })

  test('requesting one adds a Requested row that shows when its link stops working', async ({
    browser,
  }) => {
    const { page, context } = await openAs(browser, 'recruiter', '/staff/clinicians/c-omar')
    await tab(page, 'References')
    await page.getByRole('button', { name: 'Request a reference' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('button', { name: 'Send request' })).toBeDisabled()
    await dialog.getByLabel('Referee name').fill('Dr. Lin Chao')
    await dialog.getByLabel('Referee email').fill('lin.chao@example.org')
    await dialog.getByRole('button', { name: 'Send request' }).click()
    await expect(dialog).toHaveCount(0)
    const row = page.getByRole('row', { name: /Lin Chao/ })
    await expect(row).toContainText('Requested')
    await expect(row).toContainText('Link open until')
    await context.close()
  })

  test('a bad referee address is refused beside the field', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'recruiter', '/staff/clinicians/c-omar')
    await tab(page, 'References')
    await page.getByRole('button', { name: 'Request a reference' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Referee name').fill('Someone')
    await dialog.getByLabel('Referee email').fill('someone-at-example')
    await dialog.getByRole('button', { name: 'Send request' }).click()
    await expect(dialog.locator('.field .error')).toHaveText('Enter a valid email address.')
    await context.close()
  })

  test('a credentialer marks a received reference verified; a recruiter is not offered it', async ({
    browser,
  }) => {
    const recruiter = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana')
    await tab(recruiter.page, 'References')
    await expect(recruiter.page.getByRole('button', { name: 'Mark verified' })).toHaveCount(0)
    await recruiter.context.close()
    const { page, context } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    await tab(page, 'References')
    await page.getByRole('button', { name: 'Mark verified' }).click()
    await expect(page.getByRole('row', { name: /Helen Park/ })).toContainText('Verified')
    await expect(page.getByRole('button', { name: 'Mark verified' })).toHaveCount(0)
    await context.close()
  })

  test('a viewer sees the answers and no buttons', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'viewer', '/staff/clinicians/c-dana')
    await tab(page, 'References')
    await expect(page.getByRole('row', { name: /Helen Park/ })).toBeVisible()
    await expect(
      page.getByRole('button', { name: /Request a reference|Mark verified/ }),
    ).toHaveCount(0)
    await context.close()
  })
})

test.describe("the referee's form", () => {
  async function withReferee(browser: import('@playwright/test').Browser) {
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
    await session.page.goto('/r/open-ref-token')
    await expect(session.page.getByRole('heading', { name: /Reference for/ })).toBeVisible()
    return session
  }

  test('greets the referee by name, says whose reference it is and when the link stops working', async ({
    browser,
  }) => {
    const { page, context } = await withReferee(browser)
    await expect(page.getByRole('heading', { name: 'Reference for Dana Reyes' })).toBeVisible()
    await expect(page.getByText('Hello Dr. Open Link.')).toBeVisible()
    await expect(page.getByText('(Registered Nurse)')).toBeVisible()
    await expect(page.getByText('This link stops working on 7 Nov 2026, 09:00.')).toBeVisible()
    await context.close()
  })

  test('submitting a full reference thanks them, and the staff screen then shows it', async ({
    browser,
  }) => {
    const { page, context, world, scenario } = await withReferee(browser)
    await page.getByLabel('How do you know them?').fill('I was her charge nurse.')
    await page.getByLabel('For how long?').selectOption('3 to 5 years')
    await page.getByLabel('Overall rating').selectOption('4')
    await page.getByLabel('Yes').check()
    await page.getByLabel('Comments').fill('Reliable and kind.')
    await page.getByRole('button', { name: 'Send reference' }).click()
    await expect(page.getByRole('heading', { name: 'Thank you' })).toBeVisible()
    await expect(page.getByRole('status')).toContainText('Your reference has been sent.')
    expect(scenario.referees.find((r) => r.token === 'open-ref-token')?.response).toMatchObject({
      rating: 4,
      wouldRecommend: true,
      howLong: '3 to 5 years',
    })

    const staff = await openAs(browser, 'admin', '/staff/clinicians/c-dana', { world, scenario })
    await staff.page.getByRole('tab', { name: 'References' }).click()
    await expect(staff.page.getByRole('row', { name: /Open Link/ })).toContainText(
      '4/5 · would recommend',
    )
    await staff.context.close()
    await context.close()
  })

  test('declining is recorded as a decision, with different words', async ({ browser }) => {
    const { page, context, scenario } = await withReferee(browser)
    await page.getByRole('button', { name: 'I would rather not give a reference' }).click()
    await expect(page.getByRole('status')).toContainText('Your decision has been recorded.')
    expect(scenario.referees.find((r) => r.token === 'open-ref-token')?.status).toBe('Declined')
    await context.close()
  })

  test('the link works once: opening it again says it cannot be opened', async ({ browser }) => {
    const { page, context } = await withReferee(browser)
    await page.getByRole('button', { name: 'I would rather not give a reference' }).click()
    await expect(page.getByRole('heading', { name: 'Thank you' })).toBeVisible()
    await page.reload()
    await expect(page.getByRole('heading', { name: 'This link cannot be opened' })).toBeVisible()
    await context.close()
  })

  test('a wrong link says the same as an expired one', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/r/not-a-real-token')
    await expect(page.getByRole('heading', { name: 'This link cannot be opened' })).toBeVisible()
    await expect(page.getByText('not valid, has expired, or has already been used')).toBeVisible()
    await context.close()
  })

  test('an empty form cannot be sent as if it were a reference', async ({ browser }) => {
    const { page, context, scenario } = await withReferee(browser)
    await page.getByRole('button', { name: 'Send reference' }).click()
    await expect(page.getByRole('heading', { name: 'Thank you' })).toHaveCount(0)
    expect(scenario.referees.find((r) => r.token === 'open-ref-token')?.status).toBe('Requested')
    await context.close()
  })

  test('a second submit that the server refuses says the link was used, not "Unauthorized"', async ({
    browser,
  }) => {
    const { page, context, scenario } = await withReferee(browser)
    scenario.referees.find((r) => r.token === 'open-ref-token')!.status = 'Received' // used in another tab
    await page.getByLabel('How do you know them?').fill('Colleague')
    await page.getByRole('button', { name: 'Send reference' }).click()
    await expect(page.getByRole('alert')).toContainText(/already|no longer|used|expired/i)
    await context.close()
  })

  test('a server fault keeps what was typed so it can be sent again', async ({ browser }) => {
    const { page, context, scenario } = await withReferee(browser)
    scenario.fail('POST', /^reference\/form$/, 500, {
      title: 'Could not save your reference.',
      times: 1,
    })
    await page
      .getByLabel('Comments')
      .fill('A long careful paragraph the referee would hate to retype.')
    await page.getByLabel('Overall rating').selectOption('5')
    await page.getByRole('button', { name: 'Send reference' }).click()
    await expect(page.getByRole('alert')).toContainText('Could not save your reference.')
    await expect(page.getByLabel('Comments')).toHaveValue(
      'A long careful paragraph the referee would hate to retype.',
    )
    await page.getByRole('button', { name: 'Send reference' }).click()
    await expect(page.getByRole('heading', { name: 'Thank you' })).toBeVisible()
    await context.close()
  })

  test('the comment box stops at 4000 characters, with no counter to say so', async ({
    browser,
  }) => {
    const { page, context } = await withReferee(browser)
    await page.getByLabel('Comments').fill('x'.repeat(4500))
    expect(await page.getByLabel('Comments').inputValue()).toHaveLength(4000)
    await context.close()
  })

  test('the radio pair can be answered with the keyboard', async ({ browser }) => {
    const { page, context } = await withReferee(browser)
    await page.getByLabel('Yes').focus()
    await page.keyboard.press('Space')
    await expect(page.getByLabel('Yes')).toBeChecked()
    await page.keyboard.press('ArrowDown')
    await expect(page.getByLabel('No', { exact: true })).toBeChecked()
    await context.close()
  })
})
