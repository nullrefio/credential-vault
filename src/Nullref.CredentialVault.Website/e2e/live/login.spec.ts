import { expect, test } from '@playwright/test'
import { signIn, signInAsStaff } from './helpers'

test('a wrong password shows an error and stays on the login page', async ({ page }) => {
  await page.goto('/login')
  await page.getByLabel('Email').fill('admin@test.com')
  await page.getByLabel('Password').fill('not-the-password')
  await page.getByRole('button', { name: /sign in/i }).click()
  await expect(page.getByRole('alert')).toBeVisible()
  await expect(page).toHaveURL(/\/login/)
})

test('staff land on the dashboard', async ({ page }) => {
  await signInAsStaff(page)
  await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
})

test('a clinician lands on their own page and is kept out of the staff area', async ({ page }) => {
  await signIn(page, 'clinician1@test.com')
  await expect(page).toHaveURL(/\/me/)
  await expect(page.getByRole('heading', { name: 'My credentials' })).toBeVisible()
  await page.goto('/staff/clinicians')
  await expect(page).toHaveURL(/\/me/)
})

test('a viewer seat can read but is not offered edit actions', async ({ page }) => {
  await signInAsStaff(page, 'viewer@test.com')
  await page.goto('/staff/clinicians')
  await expect(page.getByRole('button', { name: 'Add a clinician' })).toHaveCount(0)
})

test('signing out of an expired session returns to login', async ({ page }) => {
  await signInAsStaff(page)
  await page.evaluate(() => sessionStorage.clear())
  await page.reload()
  await expect(page).toHaveURL(/\/login/)
})
