import { describe, expect, it } from 'vitest'
import { REPORTS, daysBackFrom, reportFileName, reportQuery } from './reports'

const choices = { asOf: '', days: 90, brandId: '', facilityId: '' }
const byKey = (key: string) => REPORTS.find((r) => r.key === key)!

describe('reportQuery', () => {
  it('counts the compliance date back from today and leaves empty filters out', () => {
    expect(reportQuery(byKey('compliance'), { ...choices, asOf: '2026-10-17' }, 'Csv', '2026-10-27')).toEqual({ format: 'Csv', daysAgo: 10 })
  })

  it('defaults the compliance date to today and passes the filters when set', () => {
    expect(reportQuery(byKey('compliance'), { ...choices, brandId: 'b1', facilityId: 'f1' }, 'Pdf', '2026-10-27')).toEqual({ format: 'Pdf', daysAgo: 0, brandId: 'b1', facilityId: 'f1' })
  })

  it('sends days for the windowed reports', () => {
    expect(reportQuery(byKey('expirations'), choices, 'Pdf', '2026-10-27')).toEqual({ format: 'Pdf', days: 90 })
    expect(reportQuery(byKey('packet-access'), { ...choices, days: 30 }, 'Csv', '2026-10-27')).toEqual({ format: 'Csv', days: 30 })
  })

  it('never goes forward in time', () => {
    expect(daysBackFrom('2027-01-01', '2026-10-27')).toBe(0)
  })

  it('names the file for the report, the day and the format', () => {
    expect(reportFileName(byKey('exclusion-screening'), 'Csv', '2026-10-27')).toBe('exclusion-screening-2026-10-27.csv')
    expect(reportFileName(byKey('compliance'), 'Pdf', '2026-10-27')).toBe('compliance-2026-10-27.pdf')
  })
})
