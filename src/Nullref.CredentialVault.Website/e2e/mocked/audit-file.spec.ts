import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('audit file', () => {
  test('a Credentialer opens the file as of a date, sees the credentials, and the date goes to the API as days back', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    await page.getByRole('button', { name: 'Audit file' }).click()
    const dialog = page.getByRole('dialog', { name: 'Audit file' })
    await expect(dialog.getByRole('row', { name: /State License/i }).first()).toBeVisible()

    // Ten days before today, whatever today is: the mock answers with its own TODAY minus the days it was asked for.
    const tenDaysAgo = new Date(Date.now() - 10 * 86_400_000).toISOString().slice(0, 10)
    await dialog.getByLabel('As of').fill(tenDaysAgo)
    await expect.poll(() => scenario.log.some((r) => r.path.endsWith('file-as-of') && r.query === '2026-10-14')).toBe(true)
  })

  test('a Recruiter has no Audit file button', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana')
    await expect(page.getByRole('heading', { name: 'Dana Reyes' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Audit file' })).toHaveCount(0)
  })

  test('the PDF button downloads a file named for the clinician and date', async ({ browser }) => {
    const { page, context } = await openAs(browser, 'credentialer', '/staff/clinicians/c-dana')
    await context.route(/\/clinician\/c-dana\/file\.pdf/, (route) => route.fulfill({ status: 200, contentType: 'application/pdf', body: '%PDF-1.4 test' }))
    await page.getByRole('button', { name: 'Audit file' }).click()
    const download = page.waitForEvent('download')
    await page.getByRole('dialog').getByRole('button', { name: 'Download PDF' }).click()
    expect((await download).suggestedFilename()).toMatch(/^clinician-file-Dana-Reyes-\d{4}-\d{2}-\d{2}\.pdf$/)
  })
})
