import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('Integrations', () => {
  test('an admin sees every connection, pushes standing to HireHub and sees it on the clinician', async ({ browser }) => {
    const session = await openAs(browser, 'admin', '/staff/integrations')
    const { page } = session

    await expect(page.getByRole('heading', { level: 1, name: 'Integrations' })).toBeVisible()
    for (const name of ['HireHub', 'Job board', 'Vendor management systems']) {
      await expect(page.getByRole('heading', { level: 2, name })).toBeVisible()
    }
    await expect(page.getByText('Connected')).toHaveCount(3)
    await expect(page.getByText('None yet')).toHaveCount(1)

    await page.getByRole('button', { name: 'Push now' }).click()
    await expect(page.getByRole('status')).toContainText('Pushed')
    await expect(page.getByText('None yet')).toHaveCount(0)

    await page.goto('/staff/clinicians/c-dana')
    await expect(page.getByText(/In HireHub as candidate/)).toBeVisible()
    await expect(page.getByText(/Standing:/)).toContainText('Verified')
    await session.context.close()
  })

  test('a recruiter has no Integrations link and is turned away from the page', async ({ browser }) => {
    const session = await openAs(browser, 'recruiter', '/staff')
    await expect(session.page.getByRole('link', { name: 'Integrations' })).toHaveCount(0)
    await session.page.goto('/staff/integrations')
    await expect(session.page.getByRole('heading', { level: 1, name: 'Integrations' })).toHaveCount(0)
    await session.context.close()
  })

  test('an admin issues a partner key (shown once), sees it listed without the key, and revokes it', async ({ browser }) => {
    const session = await openAs(browser, 'admin', '/staff/integrations')
    const { page } = session
    await expect(page.getByText('No keys yet.')).toBeVisible()
    await expect(page.getByLabel('Badge snippet')).toContainText('GetBadgeSvgAsync')

    await page.getByRole('button', { name: 'Issue a key' }).click()
    await page.getByRole('button', { name: 'Issue key' }).click()
    await expect(page.getByText('Give the key a name so you can tell who holds it.')).toBeVisible()
    await page.getByLabel('Who will hold this key?').fill('Partner job board')
    await page.getByRole('button', { name: 'Issue key' }).click()
    const key = await page.locator('.key-once').innerText()
    expect(key).toMatch(/^cvk_/)
    await page.getByRole('button', { name: 'I have copied it' }).click()

    const row = page.getByRole('row', { name: /Partner job board/ })
    await expect(row).toContainText('cvk_')
    await expect(row).not.toContainText(key)
    await expect(row).toContainText('Active')

    await page.getByRole('button', { name: 'Revoke the key for Partner job board' }).click()
    await page.getByRole('button', { name: 'Revoke key' }).click()
    await expect(row).toContainText('Revoked')
    await session.context.close()
  })
})
