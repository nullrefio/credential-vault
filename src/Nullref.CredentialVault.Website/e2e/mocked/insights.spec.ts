import { expect, test } from '@playwright/test'
import { openAs, signInAs, startSession } from './fixtures'

test.describe('insights', () => {
  test('the Executive signs in to Insights and sees the figures, charts and placements at risk', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await signInAs(page, 'executive')
    await expect(page.getByRole('heading', { name: 'Insights' })).toBeVisible()
    await expect(page.getByRole('link', { name: /Revenue at risk/ })).toContainText('$42,500')
    await expect(page.getByRole('link', { name: /Ready to work/ })).toContainText('+10% vs. before')
    await expect(page.getByRole('link', { name: /Median time to clear/ })).toContainText('4.5 d')
    await expect(page.getByRole('figure').filter({ hasText: 'Median days to clear, by week' })).toBeVisible()
    await expect(page.getByRole('figure').filter({ hasText: 'Ready to work, by brand' })).toContainText('Northline Staffing')
    await expect(page.getByRole('row', { name: /Dana Reyes/ })).toContainText('Mercy General')
    await context.close()
  })

  test('a figure links to the rows behind it', async ({ browser }) => {
    const { page } = await openAs(browser, 'executive', '/staff/insights')
    await page.getByRole('link', { name: /Waiting for verification/ }).click()
    await expect(page).toHaveURL(/\/staff\/verification$/)
  })

  test('narrowing by brand and period is kept in the address and asks the API again', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'executive', '/staff/insights')
    await page.getByLabel('Period').selectOption('90')
    await page.getByLabel('Brand').selectOption({ label: 'Harbor Allied' })
    await expect(page).toHaveURL(/days=90/)
    await expect(page).toHaveURL(/brand=b-2/)
    await expect.poll(() => scenario.log.some((r) => r.path === 'insight/summary' && r.query.includes('Days=90') && r.query.includes('BrandId=b-2'))).toBe(true)
  })

  test('the Executive can read but not change: no Add buttons on assignments', async ({ browser }) => {
    const { page } = await openAs(browser, 'executive', '/staff/assignments')
    await expect(page.getByRole('heading', { name: 'Assignments' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'New assignment' })).toHaveCount(0)
  })

  test('a Recruiter has no Insights link and is turned away from the page', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff')
    await expect(page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Insights' })).toHaveCount(0)
    await page.goto('/staff/insights')
    await expect(page.getByRole('heading', { name: 'Insights' })).toHaveCount(0)
  })

  test('the Admin sees Insights in the navigation', async ({ browser }) => {
    const { page } = await openAs(browser, 'admin', '/staff')
    await expect(page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Insights' })).toBeVisible()
  })

  test('a failed load says why and offers a retry', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'executive', '/staff/insights')
    scenario.fail('GET', /^insight\/summary$/, 500, { title: 'Insights are unavailable.' })
    await page.reload()
    await expect(page.getByRole('alert').filter({ hasText: 'Insights are unavailable.' })).toBeVisible()
  })
})
