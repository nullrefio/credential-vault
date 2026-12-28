import { expect, type Page } from '@playwright/test'
import { PASSWORD } from './world'

export async function signIn(page: Page, email: string, password = PASSWORD) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
}

export async function signInAsAdmin(page: Page) {
  await signIn(page, 'admin@test.com')
  await expect(page).toHaveURL(/\/staff$/)
}
