import { expect, test } from '@playwright/test'
import { openAs } from './fixtures'

test.describe('messaging', () => {
  test('a recruiter writes to a clinician and sees it delivered', async ({ browser }) => {
    const { page } = await openAs(browser, 'recruiter', '/staff/clinicians/c-dana?tab=messages')
    await expect(page.getByRole('heading', { name: 'Messages' })).toBeVisible()
    await page.getByRole('button', { name: 'Send a message' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('A message I write').check()
    await dialog.getByLabel('Subject').fill('Checking in')
    await dialog.getByRole('textbox', { name: 'Message' }).fill('Please upload your new license.')
    await dialog.getByRole('button', { name: /^Send/ }).click()
    await expect(page.getByRole('row', { name: /Checking in/ })).toContainText('Delivered')
  })

  test('a viewer reads the outbox but cannot send', async ({ browser }) => {
    const { page } = await openAs(browser, 'viewer', '/staff/messages')
    await expect(page.getByRole('heading', { name: 'Messages' }).first()).toBeVisible()
    await expect(page.getByRole('button', { name: 'Send a message' })).toHaveCount(0)
  })

  test('only an admin reaches the templates screen', async ({ browser }) => {
    const admin = await openAs(browser, 'admin', '/staff/settings/templates')
    await expect(admin.page.getByText('renewal-reminder').first()).toBeVisible()
    const rec = await openAs(browser, 'recruiter', '/staff/settings/templates')
    await expect(rec.page.getByText('renewal-reminder')).toHaveCount(0)
  })

  test('a clinician turns texts on and off', async ({ browser }) => {
    const { page } = await openAs(browser, 'clinician', '/me/settings')
    const box = page.getByLabel('Text me reminders and requests')
    await box.check()
    await page.getByRole('button', { name: 'Save settings' }).click()
    await expect(box).toBeChecked()
    await box.uncheck()
    await page.getByRole('button', { name: 'Save settings' }).click()
    await expect(box).not.toBeChecked()
  })
})
