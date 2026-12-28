/**
 * Demo mode: the sign-in page offers the seeded MockData accounts as one-click buttons, and a guide walks a first-time visitor
 * through the product. On by default because this is a proof of concept on invented data. A real deployment sets
 * `VITE_DEMO_MODE=false` at build time, which removes the accounts, the prefilled form and the guide.
 */
export const DEMO_MODE = import.meta.env.VITE_DEMO_MODE !== 'false'

/** Shared by every seeded login (`MockDataSeeder.MockPassword`). */
export const DEMO_PASSWORD = 'test-password-1'

export interface DemoAccount {
  key: string
  email: string
  label: string
  blurb: string
}

/** The seeded logins (`MockDataSeeder`: `AdminEmail`, `CredentialerEmail`, `RecruiterEmail`, `ViewerEmail`, `ExecutiveEmail`, `ClinicianEmail(1)`). */
export const DEMO_ACCOUNTS: DemoAccount[] = [
  { key: 'admin', email: 'admin@test.com', label: 'Admin', blurb: 'Everything, including staff seats' },
  { key: 'credentialer', email: 'credentialer@test.com', label: 'Credentialer', blurb: 'Verifies licenses and records evidence' },
  { key: 'recruiter', email: 'recruiter@test.com', label: 'Recruiter', blurb: 'Manages clinicians and builds packets' },
  { key: 'executive', email: 'executive@test.com', label: 'Executive', blurb: 'The Insights dashboard: speed, readiness, revenue at risk' },
  { key: 'viewer', email: 'viewer@test.com', label: 'Viewer', blurb: 'Read-only' },
  { key: 'clinician', email: 'clinician1@test.com', label: 'Clinician', blurb: 'Their own record, as the clinician sees it' },
]

export function demoAccount(key: string | null): DemoAccount | undefined {
  return DEMO_ACCOUNTS.find((a) => a.key === key)
}
