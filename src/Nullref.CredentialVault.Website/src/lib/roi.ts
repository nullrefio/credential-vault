/**
 * The ROI calculator's arithmetic. Pure, so it can be tested and shown on the page ("How we calculate this").
 * Every output is an estimate from the numbers the visitor typed in; nothing here is a measured customer result.
 */

export interface RoiInputs {
  placementsPerYear: number
  billRateHourly: number
  hoursPerWeek: number
  /** Gross margin, 0 to 100. */
  grossMarginPercent: number
  daysToClearNow: number
  /** The visitor's own estimate of days with Credential Vault. */
  daysToClearWith: number
  credentialers: number
  loadedCostPerCredentialer: number
  cliniciansPerCredentialer: number
  /** Share of credential checks done without a person, 0 to 100. */
  automationPercent: number
  incidentsPerYear: number
  costPerIncident: number
  /** Share of those incidents an earlier warning would catch, 0 to 100. The visitor's own estimate. */
  incidentsCaughtPercent: number
  /** What the visitor would pay per year, if they want a payback line. 0 means none entered. */
  annualPrice: number
}

export interface RoiResult {
  daysSaved: number
  revenueRecovered: number
  marginRecovered: number
  /** Credentialer full-time equivalents no longer needed for the same clinicians. */
  capacityFreedFte: number
  capacityFreedCost: number
  cliniciansPerCredentialerWith: number
  incidentCostAvoided: number
  totalAnnualBenefit: number
  /** Null when no price was entered or there is no benefit to pay it back. */
  paybackMonths: number | null
  /** Null when no price was entered. */
  netBenefit: number | null
  /** False until the visitor has entered enough to work something out. */
  hasInputs: boolean
}

export const BLANK_INPUTS: RoiInputs = {
  placementsPerYear: 0,
  billRateHourly: 0,
  hoursPerWeek: 36,
  grossMarginPercent: 0,
  daysToClearNow: 0,
  daysToClearWith: 0,
  credentialers: 0,
  loadedCostPerCredentialer: 0,
  cliniciansPerCredentialer: 0,
  automationPercent: 0,
  incidentsPerYear: 0,
  costPerIncident: 0,
  incidentsCaughtPercent: 50,
  annualPrice: 0,
}

const positive = (n: number) => (Number.isFinite(n) && n > 0 ? n : 0)
const share = (percent: number) => Math.min(Math.max(Number.isFinite(percent) ? percent : 0, 0), 100) / 100

/** The default estimate of days with the tool: five fewer than today, never below zero. */
export const defaultDaysWith = (daysNow: number) => Math.max(0, positive(daysNow) - 5)

export function calculateRoi(input: RoiInputs): RoiResult {
  const daysSaved = Math.max(0, positive(input.daysToClearNow) - positive(input.daysToClearWith))
  const revenueRecovered = positive(input.placementsPerYear) * daysSaved * (positive(input.hoursPerWeek) / 7) * positive(input.billRateHourly)
  const marginRecovered = revenueRecovered * share(input.grossMarginPercent)

  // The same clinicians need (1 - automation) of the checking work, so that share of the team is freed. Capped so a 100% entry
  // cannot claim the whole team.
  const automation = Math.min(share(input.automationPercent), 0.9)
  const capacityFreedFte = positive(input.credentialers) * automation
  const capacityFreedCost = capacityFreedFte * positive(input.loadedCostPerCredentialer)
  const cliniciansPerCredentialerWith = positive(input.cliniciansPerCredentialer) / (1 - automation)

  const incidentCostAvoided = positive(input.incidentsPerYear) * positive(input.costPerIncident) * share(input.incidentsCaughtPercent)

  const totalAnnualBenefit = marginRecovered + capacityFreedCost + incidentCostAvoided
  const price = positive(input.annualPrice)
  const paybackMonths = price > 0 && totalAnnualBenefit > 0 ? price / (totalAnnualBenefit / 12) : null

  return {
    daysSaved,
    revenueRecovered,
    marginRecovered,
    capacityFreedFte,
    capacityFreedCost,
    cliniciansPerCredentialerWith,
    incidentCostAvoided,
    totalAnnualBenefit,
    paybackMonths,
    netBenefit: price > 0 ? totalAnnualBenefit - price : null,
    hasInputs: totalAnnualBenefit > 0 || revenueRecovered > 0,
  }
}

const dollars = (n: number) => `$${Math.round(n).toLocaleString('en-US')}`

/** A plain-text summary for pasting into an email. Starts and ends by saying it is an estimate. */
export function roiSummary(input: RoiInputs, result: RoiResult): string {
  const lines = [
    'Estimate based on the numbers entered (not a measured result).',
    '',
    `Days saved per placement: ${result.daysSaved} (${input.daysToClearNow} now, ${input.daysToClearWith} estimated with Credential Vault)`,
    `Billable revenue recovered per year: ${dollars(result.revenueRecovered)}`,
    `Gross margin recovered per year: ${dollars(result.marginRecovered)}`,
    `Credentialer capacity freed: ${result.capacityFreedFte.toFixed(1)} FTE (${dollars(result.capacityFreedCost)} per year)`,
  ]
  if (result.incidentCostAvoided > 0) lines.push(`Lapsed-credential cost avoided per year: ${dollars(result.incidentCostAvoided)}`)
  lines.push(`Total estimated annual benefit: ${dollars(result.totalAnnualBenefit)}`)
  if (result.paybackMonths !== null) lines.push(`Payback on a ${dollars(input.annualPrice)} yearly price: ${result.paybackMonths.toFixed(1)} months`)
  lines.push('', 'Revenue recovered = placements x days saved x hours per week / 7 x bill rate. Margin = revenue x gross margin.')
  return lines.join('\n')
}

export { dollars as formatDollars }
