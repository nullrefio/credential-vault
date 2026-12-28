import { expect, test } from '@playwright/test'
import { signIn, signInAsAdmin } from './helpers'
import { installApi, World } from './world'

/**
 * Staff seats, admin only: add a person, hand them a one-time link, they choose their own password and sign in, and an admin
 * can switch the seat off again. Nobody types or sees anyone else's password.
 */
test('an admin adds a seat, the person sets their own password, and the seat can be switched off', async ({
  browser,
}) => {
  const world = new World()
  const adminContext = await browser.newContext()
  await installApi(adminContext, world)
  const admin = await adminContext.newPage()
  await signInAsAdmin(admin)

  await admin.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Staff' }).click()
  await expect(admin.getByRole('heading', { name: 'Staff' })).toBeVisible()
  await expect(admin.getByRole('row', { name: /Priya Natarajan/ })).toContainText('(you)')
  await expect(admin.getByRole('row', { name: /Sam Okafor/ })).toContainText('Never')

  // Your own role and active flag are locked.
  await admin
    .getByRole('row', { name: /Priya Natarajan/ })
    .getByRole('button', { name: 'Edit' })
    .click()
  const dialog = admin.getByRole('dialog')
  await expect(dialog.getByLabel('Role')).toBeDisabled()
  await expect(dialog.getByLabel('Seat is active')).toBeDisabled()
  await dialog.getByRole('button', { name: 'Cancel' }).click()

  // Add a seat; the response carries a link, shown once.
  await admin.getByRole('button', { name: 'Add a seat' }).click()
  await admin.getByLabel('Name').fill('Jordan Lee')
  await admin.getByLabel('Email').fill('jordan@test.com')
  await admin.getByLabel('Role').selectOption('Recruiter')
  await admin.getByRole('button', { name: 'Add seat' }).click()
  const link = await admin.getByLabel('Setup link', { exact: true }).inputValue()
  expect(link).toMatch(/\/reset-password\?token=setup\w+&email=jordan%40test\.com$/)
  await admin.getByRole('button', { name: 'Done' }).click()
  await expect(admin.getByRole('row', { name: /Jordan Lee/ })).toContainText('Recruiter')

  // Until the link is used, the seat cannot sign in.
  const newcomer = await browser.newContext()
  await installApi(newcomer, world)
  const jordan = await newcomer.newPage()
  await signIn(jordan, 'jordan@test.com', 'anything-at-all-1')
  await expect(jordan.getByRole('alert')).toBeVisible()

  // They open the link, choose a password, and sign in. A recruiter is not offered the Staff screen.
  await jordan.goto(link)
  await jordan.getByLabel('New password', { exact: true }).fill('chosen-by-them-9')
  await jordan.getByLabel('Repeat the new password').fill('chosen-by-them-9')
  await jordan.getByRole('button', { name: 'Change password' }).click()
  await expect(jordan.getByText('Your password has been changed.')).toBeVisible()
  await signIn(jordan, 'jordan@test.com', 'chosen-by-them-9')
  await expect(jordan).toHaveURL(/\/staff$/)
  await expect(
    jordan.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Staff' }),
  ).toHaveCount(0)

  // The link is single use.
  await jordan.goto(link)
  await jordan.getByLabel('New password', { exact: true }).fill('another-pass-8')
  await jordan.getByLabel('Repeat the new password').fill('another-pass-8')
  await jordan.getByRole('button', { name: 'Change password' }).click()
  await expect(jordan.getByRole('alert')).toBeVisible()

  // Switch the seat off; they can no longer sign in.
  await admin
    .getByRole('row', { name: /Jordan Lee/ })
    .getByRole('button', { name: 'Edit' })
    .click()
  await admin.getByLabel('Seat is active').uncheck()
  await admin.getByRole('button', { name: 'Save changes' }).click()
  await admin.getByRole('button', { name: 'Deactivate seat' }).click()
  await expect(admin.getByRole('row', { name: /Jordan Lee/ })).toContainText('Deactivated')
  const later = await browser.newContext()
  await installApi(later, world)
  const again = await later.newPage()
  await signIn(again, 'jordan@test.com', 'chosen-by-them-9')
  await expect(again.getByRole('alert')).toBeVisible()

  await later.close()
  await newcomer.close()
  await adminContext.close()
})

test('a viewer never sees the Staff screen, even by address', async ({ page, context }) => {
  await installApi(context, new World())
  await signIn(page, 'viewer@test.com')
  await expect(page).toHaveURL(/\/staff$/)
  await expect(
    page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Staff' }),
  ).toHaveCount(0)
  await page.goto('/staff/seats')
  await expect(page.getByRole('alert')).toContainText('does not include access')
  await expect(page.getByRole('heading', { name: 'Staff' })).toHaveCount(0)
})
