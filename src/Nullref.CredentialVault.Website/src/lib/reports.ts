/** The audit reports the API produces. Each is one table, so each is available as CSV and PDF. */
export type ReportFormat = 'Csv' | 'Pdf'

export type ReportKind = 'compliance' | 'expirations' | 'window'

export interface ReportDefinition {
  key: string
  path: string
  title: string
  description: string
  kind: ReportKind
}

export const REPORTS: ReportDefinition[] = [
  {
    key: 'compliance',
    path: 'report/compliance',
    title: 'Credential compliance',
    description: 'Every credential on file as of a day: status, expiry, last successful check and the source it was checked against. Narrow it to a brand or a facility.',
    kind: 'compliance',
  },
  {
    key: 'expirations',
    path: 'report/expirations',
    title: 'Expirations',
    description: 'Credentials that have lapsed or lapse within the chosen number of days, soonest first.',
    kind: 'expirations',
  },
  {
    key: 'exclusion-screening',
    path: 'report/exclusion-screening',
    title: 'Exclusion screening',
    description: 'Every exclusion-list check that was run: the list, the outcome, when, and who ran it. The monthly screening evidence auditors ask for.',
    kind: 'window',
  },
  {
    key: 'verification-activity',
    path: 'report/verification-activity',
    title: 'Verification activity',
    description: 'Who checked which credential, against which source, and what the result was.',
    kind: 'window',
  },
  {
    key: 'packet-access',
    path: 'report/packet-access',
    title: 'Packet access',
    description: 'Every time a facility opened a shared packet or downloaded something from it.',
    kind: 'window',
  },
]

export const WINDOW_CHOICES = [30, 90, 180, 365]
export const EXPIRY_CHOICES = [30, 60, 90, 180]

export interface ReportChoices {
  /** yyyy-mm-dd, for the compliance report. */
  asOf: string
  days: number
  brandId: string
  facilityId: string
}

/** Whole days from the chosen day back to today (UTC), which is how the API takes a date. */
export const daysBackFrom = (asOf: string, now: string) => Math.max(0, Math.round((Date.parse(now) - Date.parse(asOf)) / 86_400_000))

/** The query string values for a report; empty choices are left out so the API applies its defaults. */
export function reportQuery(report: ReportDefinition, choices: ReportChoices, format: ReportFormat, today: string): Record<string, string | number> {
  const query: Record<string, string | number> = { format }
  if (report.kind === 'compliance') {
    query.daysAgo = daysBackFrom(choices.asOf || today, today)
    if (choices.brandId) query.brandId = choices.brandId
    if (choices.facilityId) query.facilityId = choices.facilityId
  } else {
    query.days = choices.days
  }
  return query
}

export const reportFileName = (report: ReportDefinition, format: ReportFormat, today: string) =>
  `${report.key}-${today}.${format === 'Csv' ? 'csv' : 'pdf'}`
