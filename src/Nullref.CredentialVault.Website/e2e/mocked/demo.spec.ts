import { expect, test } from '@playwright/test'
import { installApi, World } from './world'

test.beforeEach(async ({ context }) => {
  await installApi(context, new World())
})

test('the home page opens the demo as admin in one click, and the guide ticks off what was visited', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { level: 1 })).toContainText('Know every clinician')
  await page.getByRole('link', { name: 'Open the live demo' }).first().click()
  await expect(page).toHaveURL(/\/staff$/)

  const guide = page.getByRole('complementary', { name: 'Demo guide' })
  await expect(guide).toContainText('Admin role')
  await expect(guide).toContainText('1 of 6 steps seen')

  await guide.getByRole('link', { name: 'Verify a license', exact: true }).click()
  await expect(page).toHaveURL(/\/staff\/verification/)
  await expect(guide).toContainText('2 of 6 steps seen')

  await guide.getByRole('button', { name: 'Hide' }).click()
  await expect(page.getByRole('button', { name: /Demo guide/ })).toContainText('2/6')
})

test('the sign-in page offers each seeded role with no typing', async ({ page }) => {
  await page.goto('/login')
  await page.getByRole('button', { name: 'Clinician' }).click()
  await expect(page).toHaveURL(/\/me$/)
  await expect(page.getByRole('complementary', { name: 'Demo guide' })).toBeVisible()

  await page.getByRole('button', { name: 'Switch demo user' }).click()
  await expect(page).toHaveURL(/\/login/)
  await page.getByRole('button', { name: 'Viewer' }).click()
  await expect(page).toHaveURL(/\/staff$/)
  await expect(page.getByText('Viewer role')).toBeVisible()
  // A viewer's guide leaves out the steps their seat cannot do.
  await expect(page.getByRole('complementary', { name: 'Demo guide' }).getByRole('link', { name: 'Manage staff seats' })).toHaveCount(0)
})

test('the demo form starts filled in, so Sign in works at once', async ({ page }) => {
  await page.goto('/login')
  await expect(page.getByLabel('Email')).toHaveValue('admin@test.com')
  await page.getByRole('button', { name: 'Sign in', exact: true }).click()
  await expect(page).toHaveURL(/\/staff$/)
})

test('the home page video downloads nothing until play is pressed, then shows a loader until it plays', async ({ page }) => {
  const videoRequests: string[] = []
  // Hold the video request open so the loader panel stays on screen; the real file is on the production site.
  await page.route('https://credentialvault.cc/demo/demo.mp4', (route) => {
    videoRequests.push(route.request().url())
    // Never fulfilled until the test ends.
  })

  await page.goto('/')
  const video = page.getByLabel('Credential Vault narrated walkthrough')
  await video.scrollIntoViewIfNeeded()
  await expect(video).toHaveAttribute('preload', 'none')
  await expect(video).not.toHaveAttribute('src', /.+/)
  expect(videoRequests).toHaveLength(0)

  await page.getByRole('button', { name: /Watch the demo/ }).click()
  await expect(page.getByRole('status').filter({ hasText: 'Loading the video' })).toBeVisible()
  await expect(video).toHaveAttribute('src', 'https://credentialvault.cc/demo/demo.mp4')
  await expect.poll(() => videoRequests.length).toBeGreaterThan(0)
})
