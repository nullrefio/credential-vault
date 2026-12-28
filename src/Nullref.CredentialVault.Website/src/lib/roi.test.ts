import { describe, expect, it } from 'vitest'
import { BLANK_INPUTS, calculateRoi, defaultDaysWith, roiSummary, type RoiInputs } from './roi'

const base: RoiInputs = {
  ...BLANK_INPUTS,
  placementsPerYear: 100,
  billRateHourly: 70,
  hoursPerWeek: 35,
  grossMarginPercent: 20,
  daysToClearNow: 30,
  daysToClearWith: 20,
  credentialers: 4,
  loadedCostPerCredentialer: 80000,
  cliniciansPerCredentialer: 150,
  automationPercent: 25,
}

describe('calculateRoi', () => {
  it('recovers revenue as placements x days saved x hours per week / 7 x bill rate', () => {
    const r = calculateRoi(base)
    expect(r.daysSaved).toBe(10)
    // 100 placements x 10 days x (35 / 7 = 5 hours a day) x $70
    expect(r.revenueRecovered).toBe(350000)
    expect(r.marginRecovered).toBe(70000)
  })

  it('frees the automated share of the team and raises clinicians per credentialer', () => {
    const r = calculateRoi(base)
    expect(r.capacityFreedFte).toBe(1)
    expect(r.capacityFreedCost).toBe(80000)
    expect(r.cliniciansPerCredentialerWith).toBeCloseTo(200, 6)
  })

  it('adds avoided incident cost only for the share an earlier warning would catch', () => {
    const r = calculateRoi({ ...base, incidentsPerYear: 6, costPerIncident: 5000, incidentsCaughtPercent: 50 })
    expect(r.incidentCostAvoided).toBe(15000)
    expect(r.totalAnnualBenefit).toBe(70000 + 80000 + 15000)
  })

  it('works out payback and net benefit only when a price is entered', () => {
    const none = calculateRoi(base)
    expect(none.paybackMonths).toBeNull()
    expect(none.netBenefit).toBeNull()

    const priced = calculateRoi({ ...base, annualPrice: 30000 })
    expect(priced.netBenefit).toBe(150000 - 30000)
    expect(priced.paybackMonths).toBeCloseTo(30000 / (150000 / 12), 6)
  })

  it('never reports negative days saved, and ignores nonsense inputs', () => {
    expect(calculateRoi({ ...base, daysToClearNow: 10, daysToClearWith: 20 }).daysSaved).toBe(0)
    const r = calculateRoi({ ...base, placementsPerYear: -5, billRateHourly: Number.NaN })
    expect(r.revenueRecovered).toBe(0)
  })

  it('caps automation so the whole team is never claimed', () => {
    const r = calculateRoi({ ...base, automationPercent: 100 })
    expect(r.capacityFreedFte).toBeCloseTo(3.6, 6)
  })

  it('reports no inputs for a blank form', () => {
    const r = calculateRoi(BLANK_INPUTS)
    expect(r.hasInputs).toBe(false)
    expect(r.totalAnnualBenefit).toBe(0)
    expect(r.paybackMonths).toBeNull()
  })
})

describe('defaults and summary', () => {
  it('defaults the estimate to five days fewer, never below zero', () => {
    expect(defaultDaysWith(30)).toBe(25)
    expect(defaultDaysWith(3)).toBe(0)
  })

  it('writes a summary that says it is an estimate and shows the formula', () => {
    const text = roiSummary(base, calculateRoi(base))
    expect(text).toMatch(/^Estimate based on the numbers entered/)
    expect(text).toContain('$350,000')
    expect(text).toContain('placements x days saved x hours per week / 7 x bill rate')
  })
})
