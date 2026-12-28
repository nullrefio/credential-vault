import type { InsightMetric } from './types'

/** Formats a metric's figure in its unit. `null` means there is no data for the window. */
export function formatMetric(value: number | null | undefined, unit: string): string {
  if (value === null || value === undefined) return '—'
  const n = (digits: number) => value.toLocaleString('en-US', { maximumFractionDigits: digits })
  switch (unit) {
    case 'percent':
      return `${n(0)}%`
    case 'dollars':
      return `$${n(0)}`
    case 'days':
      return `${n(1)} d`
    case 'hours':
      return `${n(1)} h`
    case 'perWeek':
      return n(1)
    default:
      return n(0)
  }
}

export type Movement = { text: string; tone: 'good' | 'bad' | 'flat' }

/**
 * How a figure moved against the window before it. Whether up is good depends on the metric (revenue at risk falling is
 * good), so the tone follows `goodDirection`, not the sign.
 */
export function movement(metric: Pick<InsightMetric, 'value' | 'previousValue' | 'goodDirection' | 'unit'>): Movement | null {
  const { value, previousValue } = metric
  if (value === null || value === undefined || previousValue === null || previousValue === undefined) return null
  const change = value - previousValue
  if (Math.abs(change) < 0.05) return { text: 'No change', tone: 'flat' }
  const sign = change > 0 ? '+' : '−'
  const text = `${sign}${formatMetric(Math.abs(change), metric.unit)} vs. before`
  if (metric.goodDirection === 'None') return { text, tone: 'flat' }
  const good = (change > 0) === (metric.goodDirection === 'Up')
  return { text, tone: good ? 'good' : 'bad' }
}

/** Finds one metric by key. */
export const metricByKey = (metrics: readonly InsightMetric[] | null | undefined, key: string) => metrics?.find((m) => m.key === key)
