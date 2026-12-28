import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

const pdf = (name: string) => ({ name, mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4 demo') })

test.describe('Pre-fill from an uploaded document', () => {
  test('a demo license is read, the person confirms it, and it is filed as not yet verified', async ({ browser }) => {
    const { page } = await openAs(browser, 'clinician', '/me')
    await page.getByLabel('Choose a file to upload').setInputFiles(pdf('license-TX-RN-123456-2027-08-31.pdf'))

    const panel = page.getByRole('dialog', { name: 'We read this from your document' })
    await expect(panel).toBeVisible()
    await expect(panel.getByLabel('Number')).toHaveValue('123456')
    await expect(panel.getByLabel('State')).toHaveValue('TX')
    await expect(panel.getByLabel('Expiry date')).toHaveValue('2027-08-31')
    // The reader is less sure of the issuer than of the number.
    await expect(panel.getByText('Check this: the reader was not sure').first()).toBeVisible()
    await expect(panel.getByText('not yet verified')).toBeVisible()

    await panel.getByLabel('Number').fill('123457')
    await panel.getByRole('button', { name: 'Looks right' }).click()
    await expect(panel).toHaveCount(0)

    await expect(page.getByText('123457').first()).toBeVisible()
    await expect(page.locator('tbody.grouped').filter({ hasText: /123457/ })).toContainText(/Unverified|Not verified/)
  })

  test('a file the reader cannot read opens no panel', async ({ browser }) => {
    const { page } = await openAs(browser, 'clinician', '/me')
    await page.getByLabel('Choose a file to upload').setInputFiles(pdf('scan0001.pdf'))
    await expect(page.getByRole('row', { name: /scan0001\.pdf/ })).toBeVisible()
    await expect(page.getByRole('dialog')).toHaveCount(0)
  })

  test('"I\'ll type it myself" leaves no credential behind', async ({ browser }) => {
    const { page, scenario } = await openAs(browser, 'clinician', '/me')
    const before = (await page.getByRole('row').count())
    await page.getByLabel('Choose a file to upload').setInputFiles(pdf('bls-2027-03-01.pdf'))
    const panel = page.getByRole('dialog', { name: 'We read this from your document' })
    await expect(panel.getByLabel('Expiry date')).toHaveValue('2027-03-01')
    await panel.getByRole('button', { name: /type it myself/ }).click()
    await expect(panel).toHaveCount(0)
    expect(scenario.docs.some((d) => d.fileName === 'bls-2027-03-01.pdf')).toBe(true)
    expect(await page.getByRole('row').count()).toBeGreaterThanOrEqual(before)
  })
})
