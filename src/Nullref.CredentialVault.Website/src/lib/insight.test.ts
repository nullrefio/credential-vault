import { describe, expect, it } from 'vitest'
import { formatMetric, movement } from './insight'

describe('formatMetric', () => {
  it('formats each unit, and shows a dash for no data', () => {
    expect(formatMetric(87.4, 'percent')).toBe('87%')
    expect(formatMetric(12500, 'dollars')).toBe('$12,500')
    expect(formatMetric(2.25, 'days')).toBe('2.3 d')
    expect(formatMetric(5, 'hours')).toBe('5 h')
    expect(formatMetric(3, 'count')).toBe('3')
    expect(formatMetric(null, 'percent')).toBe('—')
  })
})

describe('movement', () => {
  it('judges the change by the metric’s good direction, not its sign', () => {
    expect(movement({ value: 5, previousValue: 9, goodDirection: 'Down', unit: 'count' })).toEqual({ text: '−4 vs. before', tone: 'good' })
    expect(movement({ value: 90, previousValue: 80, goodDirection: 'Down', unit: 'percent' })?.tone).toBe('bad')
    expect(movement({ value: 90, previousValue: 80, goodDirection: 'Up', unit: 'percent' })?.tone).toBe('good')
    expect(movement({ value: 9, previousValue: 4, goodDirection: 'None', unit: 'count' })?.tone).toBe('flat')
  })
  it('says nothing without a previous reading, and no change when equal', () => {
    expect(movement({ value: 5, previousValue: null, goodDirection: 'Up', unit: 'count' })).toBeNull()
    expect(movement({ value: 5, previousValue: 5, goodDirection: 'Up', unit: 'count' })?.tone).toBe('flat')
  })
})

import { daysBack } from '../components/vault/AuditFileDialog'

describe('daysBack', () => {
  it('counts whole days from the chosen day to today, never below zero', () => {
    expect(daysBack('2026-10-14', '2026-10-24')).toBe(10)
    expect(daysBack('2026-10-24', '2026-10-24')).toBe(0)
    expect(daysBack('2026-11-01', '2026-10-24')).toBe(0)
  })
})
