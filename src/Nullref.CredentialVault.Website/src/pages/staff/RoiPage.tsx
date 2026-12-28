import { Link } from 'react-router-dom'
import { RoiCalculator } from '../../components/RoiCalculator'
import { SkeletonList } from '../../components/Skeleton'
import { ErrorNotice, PageHead } from '../../components/ui'
import { useMe } from '../../auth/auth'
import { metricByKey } from '../../lib/insight'
import { can } from '../../lib/permissions'
import { useAssignments, useInsightSummary } from '../../lib/queries'
import type { RoiInputs } from '../../lib/roi'

const round = (n: number) => Math.round(n)

/** The same calculator, opened with the agency's own figures from the last year of Insights and assignments. */
export default function StaffRoiPage() {
  const me = useMe()
  const summary = useInsightSummary({ days: 365 })
  const assignments = useAssignments({ pageSize: 100, order: 'startDate,desc' }, can(me, 'AssignmentView'))

  const pending = summary.isPending || assignments.isPending
  const error = summary.error ?? assignments.error

  const initial: Partial<RoiInputs> = {}
  let source = 'Opened with your own figures where we have them. Change any number.'
  if (summary.data && assignments.data) {
    const ready = metricByKey(summary.data.metrics, 'assignment.time_to_ready.median_days') ?? metricByKey(summary.data.metrics, 'time_to_clear.median_days')
    const automation = metricByKey(summary.data.metrics, 'automation.rate')
    const lastYear = new Date()
    lastYear.setFullYear(lastYear.getFullYear() - 1)
    const recent = assignments.data.items.filter((a) => a.status !== 'Cancelled' && new Date(a.startDate) >= lastYear)
    const rated = recent.filter((a) => a.billRateHourly)
    if (recent.length > 0) initial.placementsPerYear = recent.length
    if (rated.length > 0) {
      initial.billRateHourly = round(rated.reduce((sum, a) => sum + (a.billRateHourly ?? 0), 0) / rated.length)
      const hours = rated.filter((a) => a.hoursPerWeek)
      if (hours.length > 0) initial.hoursPerWeek = round(hours.reduce((sum, a) => sum + (a.hoursPerWeek ?? 0), 0) / hours.length)
    }
    if (ready?.value !== null && ready?.value !== undefined) initial.daysToClearNow = round(ready.value)
    if (automation?.value !== null && automation?.value !== undefined) initial.automationPercent = round(automation.value)
    source = `Opened with your figures for the last year: ${recent.length} placements${assignments.data.totalItems > assignments.data.items.length ? ' (the latest 100 assignments)' : ''}, the average rate on those with one, the median time to clear, and the share of checks done automatically. Change any number.`
  }

  return (
    <>
      <PageHead title="ROI calculator" subtitle="What faster clearance is worth to your agency." actions={<Link to="/staff/insights">Back to Insights</Link>} />
      {pending ? (
        <SkeletonList rows={6} label="Loading your figures" />
      ) : error ? (
        <ErrorNotice error={error} onRetry={() => { void summary.refetch(); void assignments.refetch() }} />
      ) : (
        <RoiCalculator initial={initial} filledFrom={source} />
      )}
    </>
  )
}
