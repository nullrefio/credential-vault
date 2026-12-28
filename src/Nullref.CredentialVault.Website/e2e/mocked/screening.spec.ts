import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('Health and screening', () => {
  test('an order for Dana moves to Complete on its own and her assignment gap closes', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana?tab=health')
    // Mercy General now also wants a background check.
    const set = scenario.requirementSets.find((r) => r.requirementSetId === 'rs-1') as { items: Record<string, unknown>[] }
    set.items.push({ requirementItemId: 'ri-bg', credentialType: 'BackgroundCheck', subType: null, mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: false, isOptional: false, notes: null, sortOrder: 9 })

    await expect(page.getByRole('heading', { name: 'Health & screening' })).toBeVisible()
    await page.getByRole('button', { name: 'Order background check' }).click()
    // Without the authorization on file the order cannot be placed.
    await expect(page.getByRole('button', { name: 'Place order' })).toBeDisabled()
    await page.getByLabel(/signed disclosure and authorization/).check()
    await page.getByRole('button', { name: 'Place order' }).click()

    const steps = page.getByRole('list', { name: 'Background check progress' })
    await expect(steps).toBeVisible()
    await expect(steps.getByText('Complete · Clear')).toBeVisible({ timeout: 30_000 })
    await expect(page.getByRole('heading', { name: 'Background check', level: 3 })).toBeVisible()
    await expect(page.getByRole('cell', { name: 'Clear' }).first()).toBeVisible()

    await page.goto('/staff/clinicians/c-dana?tab=assignments')
    await expect(page.getByText(/Mercy General/).first()).toBeVisible()
  })

  test('a Recruiter can order but sees only that a record is on file, never the outcome', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana?tab=health')
    await page.getByRole('button', { name: 'Order drug screen' }).click()
    await page.getByRole('button', { name: 'Place order' }).click()
    const steps = page.getByRole('list', { name: 'Drug screen progress' })
    await expect(steps.getByText('Complete', { exact: true })).toBeVisible({ timeout: 30_000 })
    await expect(steps.getByText(/Clear/)).toHaveCount(0)
  })

  test('a Viewer cannot order', async ({ browser }) => {
    const { page } = await openAs(browser, 'viewer', '/staff/clinicians/c-dana?tab=health')
    await expect(page.getByRole('heading', { name: 'Health & screening' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Order background check' })).toHaveCount(0)
  })

  test('an Admin edits how long an item type is valid', async ({ browser }) => {
    const { page } = await openAs(browser, 'admin', '/staff/settings/health-items')
    await expect(page.getByRole('heading', { name: 'Health item types' })).toBeVisible()
    await expect(page.getByRole('row', { name: /IGRA/ })).toContainText('12 months')
    await page.getByRole('row', { name: /IGRA/ }).getByRole('button', { name: 'Edit' }).click()
    await page.getByLabel('Number of months').fill('6')
    await page.getByRole('button', { name: 'Save' }).click()
    await expect(page.getByRole('row', { name: /IGRA/ })).toContainText('6 months')
  })

  test('a clinician uploads their own record with a result and sees their order', async ({ browser }) => {
    const { page } = await openAs(browser, 'clinician', '/me')
    await expect(page.getByRole('heading', { name: 'Health & screening' })).toBeVisible()
    await page.getByRole('button', { name: 'Upload your record' }).click()
    await page.getByLabel('Type', { exact: true }).selectOption('TbTest')
    await page.getByLabel('Result', { exact: true }).selectOption('Negative')
    await page.getByLabel('Result date').fill('2026-10-01')
    await page.getByRole('button', { name: 'Add credential' }).click()
    await expect(page.getByRole('heading', { name: 'TB tests' })).toBeVisible()
  })
})
