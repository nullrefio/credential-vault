import { expect, test } from '@playwright/test'
import { signIn } from './helpers'
import { installApi, World } from './world'

test.beforeEach(async ({ context }) => {
  await installApi(context, new World())
})

test('a viewer seat can read everything and is offered no way to change it', async ({ page }) => {
  await signIn(page, 'viewer@test.com')
  await expect(page).toHaveURL(/\/staff$/)
  await expect(page.getByText('Viewer seat')).toBeVisible()

  await page.getByRole('link', { name: 'Clinicians' }).click()
  await expect(page.getByRole('link', { name: 'Dana Reyes' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Add a clinician' })).toHaveCount(0)

  await page.getByRole('link', { name: 'Dana Reyes' }).click()
  await expect(page.getByRole('button', { name: 'Add a credential' })).toHaveCount(0)
  await expect(page.getByRole('button', { name: 'Remove' })).toHaveCount(0)
  await expect(page.getByRole('button', { name: 'History' }).first()).toBeVisible()
  await expect(page.getByRole('button', { name: 'Verify' })).toHaveCount(0)
})

test('a clinician sees only their own page and is turned back from the staff area', async ({ page }) => {
  await signIn(page, 'clinician1@test.com')
  await expect(page).toHaveURL(/\/me$/)
  await expect(page.getByRole('heading', { name: 'My credentials' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Clinicians' })).toHaveCount(0)

  // What needs attention is derived from their own credentials.
  await expect(page.getByText('expired. Upload the renewed document.')).toBeVisible()
  await expect(page.getByText('Renew it soon.')).toBeVisible()

  await page.goto('/staff/clinicians')
  await expect(page).toHaveURL(/\/me$/)
})

test('a signed-out visitor is sent to sign in, and a bad packet link is refused plainly', async ({ page }) => {
  await page.goto('/staff/alerts')
  await expect(page).toHaveURL(/\/login/)

  await page.goto('/p/not-a-real-token')
  await expect(page.getByRole('heading', { name: 'This link cannot be opened' })).toBeVisible()
})

test('signing out ends the session', async ({ page }) => {
  await signIn(page, 'admin@test.com')
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page).toHaveURL(/\/login/)
  await page.goto('/staff')
  await expect(page).toHaveURL(/\/login/)
})
