import { expect, test } from '@playwright/test'
import { openAs, startSession } from './fixtures'

test.describe('ROI calculator', () => {
  test('the public page starts blank, works out an estimate from typed numbers, and shows its sources', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/roi')
    await expect(page.getByRole('heading', { name: 'See what faster clearance is worth' })).toBeVisible()
    await expect(page.getByText('Enter your placements, bill rate and days to clear')).toBeVisible()

    await page.getByLabel('Placements per year', { exact: true }).fill('100')
    await page.getByLabel('Average bill rate', { exact: true }).fill('70')
    await page.getByLabel('Hours per week', { exact: true }).fill('35')
    await page.getByLabel('Gross margin', { exact: true }).fill('20')
    await page.getByLabel('Days from offer to cleared, today', { exact: true }).fill('30')

    // The estimate with Credential Vault starts five days under today's figure.
    await expect(page.getByLabel('Days from offer to cleared, with Credential Vault', { exact: true })).toHaveValue('25')
    await expect(page.getByText('Estimate based on the numbers you entered.')).toBeVisible()
    // 100 placements x 5 days x 5 hours a day x $70
    const output = (label: string) => page.locator('.roi-output').filter({ hasText: label })
    await expect(output('Billable revenue recovered per year')).toContainText('$175,000')
    await expect(output('Gross margin recovered per year')).toContainText('$35,000')

    await page.getByLabel('Days from offer to cleared, with Credential Vault', { exact: true }).fill('20')
    await expect(output('Billable revenue recovered per year')).toContainText('$350,000')

    await page.getByLabel('What you would pay per year', { exact: true }).fill('14000')
    await expect(page.getByText(/Pays for itself in about 2\.4 months/)).toBeVisible()

    await expect(page.getByRole('link', { name: /BlueHive/ })).toHaveAttribute('href', /bluehive\.com/)
    await expect(page.getByRole('link', { name: /Medwave/ })).toHaveAttribute('href', /medwave\.io/)
    await context.close()
  })

  test('the home page links to it', async ({ browser }) => {
    const { page, context } = await startSession(browser)
    await page.goto('/')
    await page.getByRole('link', { name: 'See what faster clearance is worth' }).first().click()
    await expect(page).toHaveURL(/\/roi$/)
    await context.close()
  })

  test('the in-app page opens with the agency’s own figures', async ({ browser }) => {
    const { page } = await openAs(browser, 'executive', '/staff/insights')
    await page.getByRole('link', { name: 'Open ROI calculator' }).click()
    await expect(page).toHaveURL(/\/staff\/insights\/roi$/)
    await expect(page.getByText(/Opened with your figures for the last year/)).toBeVisible()
    await expect(page.getByLabel('Average bill rate', { exact: true })).toHaveValue('99')
    await expect(page.getByLabel('Checks done without a person', { exact: true })).toHaveValue('0')
  })

  test('a Recruiter cannot open the in-app calculator', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/insights/roi')
    await expect(page.getByRole('heading', { name: 'ROI calculator' })).toHaveCount(0)
  })

  test('Download as PDF opens the print dialog once there is an estimate', async ({ browser }) => {
    const { page } = await startSession(browser)
    await page.addInitScript(() => {
      ;(window as unknown as { printed: number }).printed = 0
      window.print = () => {
        ;(window as unknown as { printed: number }).printed += 1
      }
    })
    await page.goto('/roi')
    await page.getByLabel('Placements per year', { exact: true }).fill('100')
    await page.getByLabel('Average bill rate', { exact: true }).fill('70')
    await page.getByLabel('Hours per week', { exact: true }).fill('35')
    await page.getByLabel('Gross margin', { exact: true }).fill('20')
    await page.getByLabel('Days from offer to cleared, today', { exact: true }).fill('30')
    await page.getByRole('button', { name: 'Download as PDF' }).click()
    expect(await page.evaluate(() => (window as unknown as { printed: number }).printed)).toBe(1)
  })
})
