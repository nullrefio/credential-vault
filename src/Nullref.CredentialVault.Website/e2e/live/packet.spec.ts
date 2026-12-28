import { expect, test } from '@playwright/test'
import { signInAsStaff } from './helpers'

test('staff build a packet and a stranger opens it without signing in', async ({ page, browser }) => {
  await signInAsStaff(page)
  // Walk the clinicians until one has something verified to put in a packet (the seed leaves most with some).
  const boxes = page.getByRole('checkbox')
  let found = false
  for (let i = 0; i < 12 && !found; i++) {
    await page.goto('/staff/clinicians')
    await page.locator('main table tbody a').nth(i).click()
    await page.getByRole('tab', { name: 'Packets' }).click()
    await page.getByRole('link', { name: 'Build a packet' }).click()
    await expect(page.getByRole('heading', { name: 'Build a packet' })).toBeVisible()
    await page.waitForLoadState('networkidle')
    found = (await boxes.count()) > 0
  }
  test.skip(!found, 'no clinician in the first dozen has anything verified; check the seed')
  await boxes.first().check()
  await page.getByLabel('Title').fill('Medical staff office review')
  await page.getByRole('button', { name: 'Create packet link' }).click()

  const link = await page.getByLabel('Packet link').inputValue()
  expect(link).toMatch(/\/p\/.+/)

  // A fresh context has no session at all.
  const stranger = await browser.newContext()
  const open = await stranger.newPage()
  await open.goto(link)
  await expect(open.getByRole('heading', { name: 'Medical staff office review' })).toBeVisible()
  await expect(open.getByText(/confirm anything you rely on/i)).toBeVisible()
  await stranger.close()

  // Revoke it; the same link must now fail.
  await page.getByRole('button', { name: 'Revoke' }).first().click()
  await page.getByRole('dialog').getByRole('button', { name: 'Revoke link' }).click()
  const again = await browser.newContext()
  const closed = await again.newPage()
  await closed.goto(link)
  await expect(closed.getByRole('heading', { name: 'This link cannot be opened' })).toBeVisible()
  await again.close()
})
