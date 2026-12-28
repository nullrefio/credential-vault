import { Link, useSearchParams } from 'react-router-dom'
import { BarChart } from '../../components/charts/BarChart'
import { LineChart } from '../../components/charts/LineChart'
import { Sparkline } from '../../components/charts/Sparkline'
import { SkeletonTable } from '../../components/Skeleton'
import { Empty, ErrorNotice, PageHead } from '../../components/ui'
import { ReadinessBadge, dateSpan } from '../../components/vault/AssignmentParts'
import { useMe } from '../../auth/auth'
import { formatDate } from '../../lib/format'
import { formatMetric, metricByKey, movement } from '../../lib/insight'
import { can } from '../../lib/permissions'
import { useAtRisk, useBrands, useInsightSummary, useInsightTrend } from '../../lib/queries'
import type { InsightMetric } from '../../lib/types'

const DAY_CHOICES = [7, 30, 90, 180, 365]
const HEADLINE = ['readiness.rate', 'clinicians.cleared.rate', 'time_to_clear.median_days', 'revenue_at_risk']
const TREND_WEEKS = 12

/** One figure with how it moved and a small trend. The whole tile links to the rows behind it. */
function MetricTile({ metric, brandId }: { metric: InsightMetric; brandId?: string }) {
  const trend = useInsightTrend({ key: metric.key, weeks: TREND_WEEKS, brandId })
  const move = movement(metric)
  const body = (
    <>
      <div className="value">{formatMetric(metric.value, metric.unit)}</div>
      <div className="label">{metric.label}</div>
      {move && <div className={`move ${move.tone}`}>{move.text}</div>}
      <Sparkline values={(trend.data?.points ?? []).map((p) => p.value)} label={`${metric.label}, last ${TREND_WEEKS} weeks`} />
    </>
  )
  return metric.linkPath ? (
    <Link className="tile" to={metric.linkPath}>
      {body}
    </Link>
  ) : (
    <div className="tile">{body}</div>
  )
}

/** The executive view: how fast clinicians clear, how ready placements are, and what is at risk. Executive and Admin only. */
export default function InsightsPage() {
  const me = useMe()
  const [params, setParams] = useSearchParams()
  const days = DAY_CHOICES.includes(Number(params.get('days'))) ? Number(params.get('days')) : 30
  const brandId = params.get('brand') || undefined
  const set = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }

  const brands = useBrands()
  const summary = useInsightSummary({ days, brandId })
  const atRisk = useAtRisk({ days, brandId })
  const queueAge = useInsightTrend({ key: 'queue.age.median_hours', weeks: 26, brandId })
  const showRates = can(me, 'AssignmentRates')

  const metrics = (summary.data?.metrics ?? []).filter((m) => showRates || (m.key !== 'revenue_at_risk' && m.key !== 'revenue_protected'))
  const headline = HEADLINE.map((k) => metricByKey(metrics, k)).filter((m): m is InsightMetric => !!m)
  const rest = metrics.filter((m) => !HEADLINE.includes(m.key))

  return (
    <>
      <PageHead
        title="Insights"
        subtitle={summary.data ? `${formatDate(summary.data.from)} to ${formatDate(summary.data.to)}, compared with the same length of time before.` : 'How credentialing is going.'}
        actions={
          <>
            <Link to="/staff/insights/roi">Open ROI calculator</Link>
            <label className="inline-field">
              <span className="visually-hidden">Brand</span>
              <select value={brandId ?? ''} onChange={(e) => set('brand', e.target.value)} aria-label="Brand">
                <option value="">All brands</option>
                {(brands.data?.items ?? []).map((b) => (
                  <option key={b.brandId} value={b.brandId}>
                    {b.name}
                  </option>
                ))}
              </select>
            </label>
            <label className="inline-field">
              <span className="visually-hidden">Period</span>
              <select value={days} onChange={(e) => set('days', e.target.value === '30' ? '' : e.target.value)} aria-label="Period">
                {DAY_CHOICES.map((d) => (
                  <option key={d} value={d}>
                    Last {d} days
                  </option>
                ))}
              </select>
            </label>
          </>
        }
      />

      {summary.isPending || summary.isPlaceholderData ? (
        <SkeletonTable columns={[{}, {}, {}, {}]} rows={3} label="Loading the figures" />
      ) : summary.isError ? (
        <ErrorNotice error={summary.error} onRetry={() => summary.refetch()} />
      ) : (
        <>
          <div className="insight-tiles" aria-label="Headline figures">
            {headline.map((m) => (
              <MetricTile key={m.key} metric={m} brandId={brandId} />
            ))}
          </div>
          <div className="insight-tiles" aria-label="More figures">
            {rest.map((m) => (
              <MetricTile key={m.key} metric={m} brandId={brandId} />
            ))}
          </div>

          <div className="chart-grid">
            <LineChart
              title="Median days to clear, by week"
              unit="days"
              points={(summary.data.timeToClearByWeek ?? [])
                .filter((w) => w.medianDays !== null && w.medianDays !== undefined)
                .map((w) => ({ label: formatDate(w.weekStart), value: w.medianDays as number }))}
            />
            <BarChart
              title="Ready to work, by brand"
              bars={(summary.data.readinessByBrand ?? []).map((b) => ({ label: b.brandName, value: b.ready, total: b.total }))}
            />
            <LineChart
              title="Median wait in the verification queue, by day"
              unit="hours"
              points={(queueAge.data?.points ?? []).map((p) => ({ label: formatDate(p.date), value: p.value }))}
            />
            <BarChart title="How credentials were verified" bars={(summary.data.sources ?? []).map((s) => ({ label: s.source, value: s.count }))} />
          </div>
        </>
      )}

      <section aria-labelledby="at-risk-heading">
        <h2 id="at-risk-heading">Placements at risk</h2>
        {atRisk.isPending || atRisk.isPlaceholderData ? (
          <SkeletonTable columns={[{ header: 'Clinician' }, { header: 'Facility' }, { header: 'Dates' }, { header: 'Readiness' }, { header: 'Why' }]} rows={3} label="Loading placements at risk" />
        ) : atRisk.isError ? (
          <ErrorNotice error={atRisk.error} onRetry={() => atRisk.refetch()} />
        ) : atRisk.data.items.length === 0 ? (
          <Empty>No placements are at risk.</Empty>
        ) : (
          <div className="table-wrap">
            <table className="data">
              <caption className="visually-hidden">Placements that are not ready or at risk</caption>
              <thead>
                <tr>
                  <th scope="col">Clinician</th>
                  <th scope="col">Facility</th>
                  <th scope="col">Dates</th>
                  <th scope="col">Readiness</th>
                  <th scope="col">Why</th>
                  {showRates && <th scope="col">Revenue at risk</th>}
                </tr>
              </thead>
              <tbody>
                {atRisk.data.items.map((a) => (
                  <tr key={a.assignmentId}>
                    <td>
                      <Link to={`/staff/assignments/${a.assignmentId}`}>{a.clinicianName}</Link>
                    </td>
                    <td>{a.facilityName}</td>
                    <td>{dateSpan(a)}</td>
                    <td>
                      <ReadinessBadge status={a.readinessStatus} />
                    </td>
                    <td>{a.reason ?? '—'}</td>
                    {showRates && <td>{formatMetric(a.amountAtRisk, 'dollars')}</td>}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
