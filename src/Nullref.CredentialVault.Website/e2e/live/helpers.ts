import { expect, type Page } from '@playwright/test'

export const PASSWORD = 'test-password-1'

export async function signIn(page: Page, email: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(PASSWORD)
  await page.getByRole('button', { name: /sign in/i }).click()
}

export async function signInAsStaff(page: Page, email = 'admin@test.com') {
  await signIn(page, email)
  await expect(page).toHaveURL(/\/staff/)
}
