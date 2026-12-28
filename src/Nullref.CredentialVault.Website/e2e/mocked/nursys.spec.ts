import { expect, test } from '@playwright/test'
import { openAs, startSession } from './fixtures'

test.describe('Nursys and the Nurse Licensure Compact', () => {
  test('a nurse license says it was checked through Nursys and is a multistate license', async ({ browser }) => {
    const { page } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    const row = page.locator('tbody.grouped').filter({ hasText: /RN-884213/ })
    await expect(row).toContainText('Checked through Nursys')
    await expect(row).toContainText('Multistate (compact) · TX')
    // A license nobody checked through Nursys says nothing of the sort.
    await expect(page.locator('tbody.grouped').filter({ hasText: /RN-9921307/ })).not.toContainText('Checked through Nursys')
  })

  test('the Verify dialog offers Check Nursys for a nurse license, even with no NPI', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    scenario.automatic = { requiresManual: false, message: 'Checked through Nursys.' }
    await page.locator('tbody.grouped').filter({ hasText: /RN-884213/ }).getByRole('button', { name: 'Verify' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText(/covers every state/)).toBeVisible()
    await dialog.getByRole('button', { name: 'Check Nursys' }).click()
    await expect(dialog.getByRole('status')).toContainText('Checked through Nursys.')
  })

  test('the multistate box shows only for a nurse license from a compact state', async ({ browser }) => {
    const { page } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    await page.getByRole('button', { name: 'Add a credential' }).click()
    const dialog = page.getByRole('dialog')
    const box = dialog.getByLabel('Multistate license (Nurse Licensure Compact)')
    await expect(box).toHaveCount(0)
    await dialog.getByLabel('State', { exact: true }).fill('TX')
    await expect(box).toBeVisible()
    await dialog.getByLabel('State', { exact: true }).fill('MA')
    await expect(box).toHaveCount(0)
    await dialog.getByLabel('State', { exact: true }).fill('FL')
    await box.check()
    await dialog.getByLabel('Number', { exact: true }).fill('RN-555')
    await dialog.getByRole('button', { name: 'Add credential' }).click()
    await expect(page.locator('tbody.grouped').filter({ hasText: /RN-555/ })).toContainText('Multistate (compact) · FL')
  })

  test('a Texas compact license meets a Florida requirement line and the checklist says why', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/assignments')
    scenario.assignments.push({
      assignmentId: 'as-3', clinicianId: 'c-dana', facilityId: 'f-2', requirementSetId: 'rs-lib', unit: null,
      startDate: '2027-02-01', endDate: '2027-04-01', status: 'Confirmed', billRateHourly: null, hoursPerWeek: null,
    })
    await page.goto('/staff/assignments/as-3')
    const license = page.getByRole('row', { name: /State License/i })
    await expect(license).toContainText('Met')
    await expect(license).toContainText('Multistate (compact) license from TX')
  })

  test('the home page says nurse licenses are checked through Nursys', async ({ browser }) => {
    const { page } = await startSession(browser)
    await page.goto('/')
    await expect(page.getByText('Nurse licenses in every state, confirmed through Nursys and watched for discipline')).toBeVisible()
    await expect(page.getByText(/Multistate \(compact\) licenses recognized/)).toBeVisible()
  })
})
