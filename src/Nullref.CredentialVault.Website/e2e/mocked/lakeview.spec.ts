import { expect, test } from '@playwright/test'
import { addLakeviewStory, openAs } from './fixtures'

/** Dana's story at the fictional Lakeview Regional (plan K2), told from the staff side and from hers. */
test.describe('Dana at Lakeview Regional', () => {
  test('the checklist shows two gaps, and the compact license meets the facility’s license line', async ({ browser }) => {
    const { page, scenario, world } = await openAs(browser, 'recruiter', '/staff')
    addLakeviewStory(scenario, world)
    await page.goto('/staff/assignments/as-lake')

    await expect(page.getByRole('heading', { name: 'Dana Reyes at Lakeview Regional' })).toBeVisible()
    await expect(page.getByRole('row', { name: /ACLS/ })).toContainText('Expires before the end')
    await expect(page.getByRole('row', { name: /Tb Test/i })).toContainText('Missing')
    await expect(page.getByRole('row', { name: /State License/i })).toContainText('Met')
    await expect(page.getByText('Multistate (compact) license from TX')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Submit to VMS' })).toBeDisabled()
  })

  test('requesting the missing items reaches Dana by message', async ({ browser }) => {
    const { page, scenario, world } = await openAs(browser, 'recruiter', '/staff')
    addLakeviewStory(scenario, world)
    await page.goto('/staff/assignments/as-lake')
    await page.getByRole('button', { name: 'Request missing items' }).click()
    await expect(page.getByText(/sent to dana\.reyes@example\.com/i)).toBeVisible()
    expect(scenario.messages.some((m) => m.kind === 'MissingItemsRequest')).toBe(true)
  })

  test('her background check is pending and her checklist is waiting for her signature', async ({ browser }) => {
    const staff = await openAs(browser, 'credentialer', '/staff')
    addLakeviewStory(staff.scenario, staff.world)
    await staff.page.goto('/staff/clinicians/c-dana?tab=health')
    const steps = staff.page.getByRole('list', { name: 'Background check progress' })
    await expect(steps).toBeVisible()
    await expect(steps.getByText(/Complete · /)).toHaveCount(0)
    await staff.page.goto('/staff/clinicians/c-dana?tab=checklists')
    await expect(staff.page.getByRole('row', { name: /ICU RN skills checklist/ })).toContainText('Waiting for the clinician')
    await staff.context.close()
  })

  test('Marcus Bell, the executive, lands on Insights', async ({ browser }) => {
    const { page } = await openAs(browser, 'executive', '/staff/insights')
    await expect(page.getByRole('heading', { name: 'Insights' })).toBeVisible()
    await expect(page.getByText('Marcus Bell')).toBeVisible()
  })
})
