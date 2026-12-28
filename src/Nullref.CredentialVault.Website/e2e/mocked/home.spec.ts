import { expect, test } from '@playwright/test'

/** The public front door after the expansion (plan K3): every new section is there, in order, and the copy follows the plan's rules. */
test.describe('home page', () => {
  test('has the new sections in order, each with a heading', async ({ page }) => {
    await page.goto('/')
    await expect(page.getByRole('heading', { level: 2, name: 'For owners and executives' })).toBeVisible()
    const headings = await page.getByRole('heading', { level: 2 }).allTextContents()
    const order = [
      'For owners and executives',
      'Credentialing fails quietly',
      'Everything between the offer and the first shift',
    ]
    let last = -1
    for (const h of order) {
      const at = headings.indexOf(h)
      expect(at, h).toBeGreaterThan(last)
      last = at
    }
    for (const title of ['Ready for every facility', 'Health records and screenings', 'Skills checklists and e-signature', 'Reminders that go out on their own', 'Works with your stack', 'Audit ready'])
      await expect(page.getByRole('heading', { level: 3, name: title })).toBeVisible()
    await expect(page.getByText('From offer to first shift, with every license, record and signature in one place.')).toBeVisible()
    await expect(page.getByRole('link', { name: 'Put your own numbers into the calculator' })).toHaveAttribute('href', '/roi')
  })

  test('follows the copy rules: no simulation wording, no guarantees, no customer results', async ({ page }) => {
    await page.goto('/')
    const text = (await page.locator('main').innerText()).toLowerCase()
    for (const banned of ['simulated', 'simulation', 'guarantee', 'joint commission approved', 'ncqa', 'testimonial', 'cut onboarding'])
      expect(text, banned).not.toContain(banned)
    // Every figure in an illustration is labelled as invented.
    const illustrations = page.locator('figure')
    const n = await illustrations.count()
    for (let i = 0; i < n; i++) await expect(illustrations.nth(i)).toContainText('Illustration. Invented demo data.')
  })

  test('links to the features page, which lists every group and follows the copy rules', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('link', { name: 'See every feature, one line each' }).click()
    await expect(page).toHaveURL(/\/features$/)
    await expect(page.getByRole('heading', { level: 1, name: 'Everything Credential Vault does' })).toBeVisible()
    for (const g of ['Records and verification', 'Watching and alerts', 'Facilities and placements', 'Health, screening and forms', 'Sharing and audit', 'For owners and executives', 'Works with your stack', 'Clinicians and staff'])
      await expect(page.getByRole('heading', { level: 2, name: g })).toBeVisible()
    const text = (await page.locator('main').innerText()).toLowerCase()
    for (const banned of ['simulated', 'simulation', 'guarantee', 'joint commission approved', 'ncqa', 'testimonial'])
      expect(text, banned).not.toContain(banned)
  })
})
