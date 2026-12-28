import { defineConfig, devices } from '@playwright/test'

/**
 * Two suites.
 *
 * `mocked` is hermetic: the browser is real, the site is the real Vite dev server, and the API is replaced by an in-memory
 * stand-in (`e2e/mocked/world.ts`) that mimics the contract. It runs anywhere with Node and needs no database. It proves the
 * site end to end; it does not prove the API.
 *
 * `live` runs against the real stack: the API on :6250 with a database seeded by `Nullref.CredentialVault.MockData.TestHarness`
 * (password `test-password-1`). It has never been run: no .NET SDK was available when it was written.
 */
export default defineConfig({
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: 'http://localhost:5694',
    // Times are shown in the browser's zone; pin it so the expected strings do not depend on the machine running the suite.
    timezoneId: 'UTC',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    // Lets a machine whose installed browser differs from this Playwright's pin point at it: CHROMIUM_PATH=/path/to/chrome.
    launchOptions: process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {},
  },
  projects: [
    { name: 'mocked', testDir: './e2e/mocked', use: { ...devices['Desktop Chrome'] } },
    { name: 'live', testDir: './e2e/live', use: { ...devices['Desktop Chrome'] } },
  ],
  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:5694',
    reuseExistingServer: true,
    timeout: 60_000,
  },
})
