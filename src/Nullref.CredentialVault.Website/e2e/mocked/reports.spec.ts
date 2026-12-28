import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('reports', () => {
  test('a Credentialer sees the five reports and downloads one as CSV with its parameters', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/reports')
    await expect(page.getByRole('heading', { name: 'Reports', exact: true })).toBeVisible()
    for (const title of ['Credential compliance', 'Expirations', 'Exclusion screening', 'Verification activity', 'Packet access'])
      await expect(page.getByRole('heading', { name: title })).toBeVisible()
    await expect(page.getByText('Audit-ready reports for Joint Commission, facility and payer audits')).toBeVisible()

    const card = page.getByRole('region', { name: 'Expirations' })
    await card.getByLabel('Within the next').selectOption('180')
    const download = page.waitForEvent('download')
    await card.getByRole('button', { name: 'Download CSV' }).click()
    expect((await download).suggestedFilename()).toMatch(/^expirations-\d{4}-\d{2}-\d{2}\.csv$/)
    expect(scenario.log.filter((r) => r.path === 'report/expirations').map((r) => r.query)).toEqual(['?Format=Csv&Days=180'])
  })

  test('the compliance report sends the date as days back and the chosen brand', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/reports')
    const card = page.getByRole('region', { name: 'Credential compliance' })
    const tenDaysAgo = new Date(Date.now() - 10 * 86_400_000).toISOString().slice(0, 10)
    await card.getByLabel('As of').fill(tenDaysAgo)
    await card.getByLabel('Brand').selectOption({ index: 1 })
    const download = page.waitForEvent('download')
    await card.getByRole('button', { name: 'Download PDF' }).click()
    expect((await download).suggestedFilename()).toMatch(/\.pdf$/)
    const query = scenario.log.find((r) => r.path === 'report/compliance')!.query
    expect(query).toMatch(/Format=Pdf/)
    expect(query).toMatch(/BrandId=b-\d/)
    expect(query).toMatch(/DaysAgo=10/)
  })

  test('only an Admin sees the recent exports, and a download shows up there', async ({ browser }) => {
    const credentialer = await openAs(browser, 'credentialer', '/staff/reports')
    await expect(credentialer.page.getByRole('heading', { name: 'Recent exports' })).toHaveCount(0)

    const { page } = await openAs(browser, 'admin', '/staff/reports')
    await expect(page.getByText('Nothing has been exported yet.')).toBeVisible()
    const download = page.waitForEvent('download')
    await page.getByRole('region', { name: 'Packet access' }).getByRole('button', { name: 'Download CSV' }).click()
    await download
    await page.reload()
    await expect(page.getByRole('row', { name: /packet-access-/ })).toBeVisible()
  })

  test('a Recruiter has no Reports link', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff')
    await expect(page.getByRole('navigation').getByRole('link', { name: 'Dashboard' }).first()).toBeVisible()
    await expect(page.getByRole('link', { name: 'Reports' })).toHaveCount(0)
  })
})
