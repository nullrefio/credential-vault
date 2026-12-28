import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('assignments and facilities', () => {
  test('the list shows readiness and the chips narrow it', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/assignments')
    await expect(page.getByRole('heading', { name: 'Assignments' })).toBeVisible()
    const dana = page.getByRole('row', { name: /Dana Reyes/ })
    await expect(dana).toContainText('Not ready')
    await expect(dana).toContainText('Mercy General')
    await expect(page.getByRole('row', { name: /Omar Haddad/ })).toBeVisible()

    await page.getByRole('button', { name: 'Starting in 14 days' }).click()
    await expect(page.getByRole('row', { name: /Omar Haddad/ })).toHaveCount(0)
    await expect(page.getByRole('row', { name: /Dana Reyes/ })).toBeVisible()
    await expect(page).toHaveURL(/show=soon/)
  })

  test('the checklist names each gap and flips to Ready once the gaps are closed', async ({ browser }) => {
    const { page, world } = await openAs(browser, 'credentialer', '/staff/assignments/as-1')
    await expect(page.getByRole('heading', { name: 'Dana Reyes at Mercy General' })).toBeVisible()
    await expect(page.getByRole('row', { name: /ACLS/ })).toContainText('Missing')
    await expect(page.getByRole('row', { name: /BLS/ })).toContainText('Expires before the end')
    await expect(page.getByRole('row', { name: /State License/i })).toContainText('Met')

    // The BLS card is renewed and an ACLS card is verified.
    const bls = world.find('k-2')!
    bls.expiryDate = '2027-06-30'
    bls.status = 'Verified'
    world.credentials.push({ credentialId: 'k-acls', clinicianId: 'c-dana', clinicianFirstName: 'Dana', clinicianLastName: 'Reyes', type: 'LifeSupportCertificate', subType: 'ACLS', issuingBody: 'AHA', issuingState: null, number: 'ACLS-1', issueDate: '2025-01-01', expiryDate: '2028-01-01', status: 'Verified', daysUntilExpiry: 400 } as never)
    await page.reload()
    await expect(page.locator('.badge', { hasText: /^\S?Ready$/ })).toBeVisible()
    await expect(page.getByText('Nothing outstanding')).toBeVisible()
  })

  test('request missing items sends the clinician a message', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'recruiter', '/staff/assignments/as-1')
    await page.getByRole('button', { name: 'Request missing items' }).click()
    await expect(page.getByText(/Email sent to dana\.reyes@example\.com/)).toBeVisible()
    expect(scenario.messages.some((m) => m.kind === 'MissingItemsRequest')).toBe(true)
  })

  test('build packet shows the link once', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/assignments/as-1')
    await page.getByRole('button', { name: 'Build packet' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Build packet' }).click()
    await expect(page.getByLabel('Packet link')).toHaveValue(/\/p\/asg/)
  })

  test('a recruiter creates an assignment from the clinician record', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/clinicians/c-ines?tab=assignments')
    await expect(page.getByText('No assignments yet.')).toBeVisible()
    await page.getByRole('button', { name: 'New assignment' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Facility').selectOption({ label: 'Mercy General (TX)' })
    await dialog.getByLabel('Requirements').selectOption({ label: 'Mercy General ICU RN' })
    await dialog.getByLabel('Start date').fill('2026-12-01')
    await dialog.getByLabel('End date').fill('2027-02-28')
    await dialog.getByRole('button', { name: 'Create assignment' }).click()
    await expect(page.getByRole('row', { name: /Mercy General/ })).toBeVisible()
  })

  test('bill rates are for an admin only', async ({ browser }) => {
    const rec = await openAs(browser, 'recruiter', '/staff/assignments/as-1')
    await expect(rec.page.getByRole('heading', { name: 'Dana Reyes at Mercy General' })).toBeVisible()
    await expect(rec.page.getByText(/\$98\.5\/hour/)).toHaveCount(0)
    const admin = await openAs(browser, 'admin', '/staff/assignments/as-1')
    await expect(admin.page.getByText(/\$98\.5\/hour/)).toBeVisible()
  })

  test('a viewer reads assignments but cannot change them', async ({ browser }) => {
    const { page } = await openAs(browser, 'viewer', '/staff/assignments')
    await expect(page.getByRole('row', { name: /Dana Reyes/ })).toBeVisible()
    await expect(page.getByRole('button', { name: 'New assignment' })).toHaveCount(0)
    await page.getByRole('link', { name: 'Dana Reyes' }).click()
    await expect(page.getByRole('button', { name: 'Request missing items' })).toHaveCount(0)
  })

  test('the credential grid says what each credential is needed for', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana')
    await expect(page.getByRole('row', { name: /Life-support/ })).toContainText('Needed for Mercy General until')
  })

  test('the dashboard counts assignments starting soon that are not ready', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff')
    const tile = page.getByRole('link', { name: /Starting in 14 days, not ready/ })
    await expect(tile).toContainText('1')
    await tile.click()
    await expect(page).toHaveURL(/\/staff\/assignments\?show=soon/)
  })

  test('a facility page edits the requirement set lines', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/facilities/f-1')
    await expect(page.getByRole('heading', { name: 'Mercy General', exact: true })).toBeVisible()
    await expect(page.getByText('Life-support certificate ACLS')).toBeVisible()
    await page.getByRole('button', { name: 'Edit Mercy General ICU RN' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Remove line 2' }).click()
    await dialog.getByRole('button', { name: 'Save changes' }).click()
    await expect(page.getByText('Life-support certificate ACLS')).toHaveCount(0)
    const set = scenario.requirementSets.find((s) => s.requirementSetId === 'rs-1')!
    expect(set.items as unknown[]).toHaveLength(2)
    // The assignment no longer lists ACLS as missing.
    await page.goto('/staff/assignments/as-1')
    await expect(page.getByRole('row', { name: /ACLS/ })).toHaveCount(0)
  })

  test('a new set can start from a library set', async ({ browser }) => {
    const { page } = await openAs(browser, 'credentialer', '/staff/facilities/f-2')
    await page.getByRole('button', { name: 'New requirement set' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Start from').selectOption({ label: 'Library: ICU nurse' })
    await expect(dialog.getByLabel('Name')).toHaveValue('Library: ICU nurse')
    await dialog.getByLabel('Name').fill('Lakeside ICU RN')
    await dialog.getByRole('button', { name: 'Create set' }).click()
    await expect(page.getByRole('heading', { name: 'Lakeside ICU RN' })).toBeVisible()
  })

  test('only staff who may edit facilities see the edit controls', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/facilities/f-1')
    await expect(page.getByRole('heading', { name: 'Mercy General', exact: true })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Edit details' })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'New requirement set' })).toHaveCount(0)
  })

  test('a facility is added from the list', async ({ browser }) => {
    const { page } = await openAs(browser, 'credentialer', '/staff/facilities')
    await page.getByRole('button', { name: 'Add a facility' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('button', { name: 'Add facility' }).click()
    await expect(dialog.getByText('Enter the facility name.')).toBeVisible()
    await dialog.getByLabel('Name').fill('Harbor View')
    await dialog.getByLabel('State').fill('wa')
    await dialog.getByRole('button', { name: 'Add facility' }).click()
    await expect(page.getByRole('heading', { name: 'Harbor View' })).toBeVisible()
  })

  test('a clinician sees their next assignment with what is missing', async ({ browser }) => {
    const { page } = await openAs(browser, 'clinician', '/me')
    await expect(page.getByRole('heading', { name: 'Your next assignment' })).toBeVisible()
    await expect(page.getByText('Mercy General', { exact: false }).first()).toBeVisible()
    await expect(page.getByRole('row', { name: /ACLS/ })).toContainText('Missing')
  })

  test('the credential form takes a sub-type', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/clinicians/c-ines')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Type', { exact: true }).selectOption('LifeSupportCertificate')
    await dialog.getByLabel('Sub-type').fill('ACLS')
    await dialog.getByRole('button', { name: 'Add credential' }).click()
    await expect(page.getByRole('row', { name: /ACLS/ })).toBeVisible()
  })
})

