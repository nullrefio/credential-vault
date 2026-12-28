import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

/** An assignment for Dana at Lakeside (which has a vendor management system) whose requirement set asks for nothing, so it is Ready. */
async function readyAssignment(browser: Parameters<typeof openAs>[0], seat: 'admin' | 'viewer' = 'admin', code = 'LK-204') {
  const session = await openAs(browser, seat, '/staff')
  const { scenario } = session
  scenario.requirementSets.push({ requirementSetId: 'rs-empty', facilityId: 'f-2', facilityName: 'Lakeside Medical', name: 'Lakeside nothing', profession: null, unit: null, isActive: true, isLibrary: false, items: [] })
  scenario.assignments.push({ assignmentId: 'as-ready', clinicianId: 'c-dana', facilityId: 'f-2', requirementSetId: 'rs-empty', unit: null, startDate: '2026-11-02', endDate: '2027-01-30', status: 'Pending', billRateHourly: null, hoursPerWeek: null })
  scenario.facilities.find((f) => f.facilityId === 'f-2')!.vmsFacilityCode = code
  await session.page.goto('/staff/assignments/as-ready')
  return session
}

test.describe('Vendor management system submission', () => {
  test('a Ready assignment is submitted and accepted, with the history shown', async ({ browser }) => {
    const { page, context } = await readyAssignment(browser)
    await expect(page.getByRole('heading', { level: 2, name: 'Vendor management system' })).toBeVisible()
    await expect(page.getByText('Nothing has been submitted yet.')).toBeVisible()

    await page.getByRole('button', { name: 'Submit to VMS' }).click()
    const row = page.getByRole('row', { name: /SIM-VMS/ })
    await expect(row).toContainText('Submitted')
    await expect(page.getByRole('button', { name: 'Submit to VMS' })).toBeDisabled()
    await expect(row).toContainText('Accepted', { timeout: 15_000 })
    await expect(row.getByRole('listitem')).toHaveCount(2)
    await context.close()
  })

  test('the facility that needs more information says what, and can be submitted again', async ({ browser }) => {
    const { page, context } = await readyAssignment(browser, 'admin', 'VMS-LAKE-02')
    await page.getByRole('button', { name: 'Submit to VMS' }).click()
    await expect(page.getByText('The facility asks for a TB questionnaire signed this year.')).toBeVisible({ timeout: 15_000 })
    await expect(page.getByRole('button', { name: 'Submit to VMS' })).toBeEnabled()
    await context.close()
  })

  test('an assignment that is not Ready cannot be submitted, a facility with no system says so, and a viewer has no button', async ({ browser }) => {
    const notReady = await openAs(browser, 'admin', '/staff/assignments/as-2')
    await expect(notReady.page.getByRole('button', { name: 'Submit to VMS' })).toBeDisabled()
    await expect(notReady.page.getByText(/Available when the assignment is Ready/)).toBeVisible()
    await notReady.page.goto('/staff/assignments/as-1')
    await expect(notReady.page.getByText('This facility has no vendor management system set up.')).toBeVisible()
    await notReady.context.close()

    const viewer = await readyAssignment(browser, 'viewer')
    await expect(viewer.page.getByRole('heading', { level: 2, name: 'Vendor management system' })).toBeVisible()
    await expect(viewer.page.getByRole('button', { name: 'Submit to VMS' })).toHaveCount(0)
    await viewer.context.close()
  })
})
