import { expect, test } from '@playwright/test'
import { signInAsStaff } from './helpers'

// Seeded data guarantees unverified state licenses exist; the queue lists them.
test('a credentialer works the queue and records a manual check', async ({ page }) => {
  await signInAsStaff(page, 'credentialer@test.com')
  await page.getByRole('link', { name: /verification/i }).first().click()
  await expect(page.getByRole('heading', { name: 'Verification queue' })).toBeVisible()

  await page.getByRole('button', { name: 'Verify' }).first().click()
  const dialog = page.getByRole('dialog')
  await expect(dialog.getByRole('heading', { name: 'History' })).toBeVisible()

  // A Verified result needs evidence, so the submit stays disabled until a file is chosen.
  await dialog.getByLabel('Result').selectOption('Failed')
  await dialog.getByLabel('Notes').fill('Board website shows no matching license.')
  await dialog.getByRole('button', { name: 'Record result' }).click()
  await expect(dialog.getByText('Recorded.')).toBeVisible()
  // The Notes box still holds the same words, so look for the history entry, not the textarea.
  await expect(dialog.getByText('Board website shows no matching license.').and(page.locator(':not(textarea)'))).toBeVisible()
})

test('recording Verified is blocked without evidence', async ({ page }) => {
  await signInAsStaff(page, 'credentialer@test.com')
  await page.goto('/staff/verification')
  await page.getByRole('button', { name: 'Verify' }).first().click()
  const dialog = page.getByRole('dialog')
  await dialog.getByLabel('Result').selectOption('Verified')
  await expect(dialog.getByRole('button', { name: 'Record result' })).toBeDisabled()
})
