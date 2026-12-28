import { useState } from 'react'
import { SkeletonTable } from '../../components/Skeleton'
import { Empty, ErrorNotice, PageHead } from '../../components/ui'
import { useMe } from '../../auth/auth'
import { downloadReport } from '../../lib/api'
import { formatDateTime } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useBrands, useFacilities, useReportExports } from '../../lib/queries'
import { EXPIRY_CHOICES, REPORTS, WINDOW_CHOICES, reportFileName, reportQuery, type ReportChoices, type ReportDefinition, type ReportFormat } from '../../lib/reports'

const today = () => new Date().toISOString().slice(0, 10)

function ReportCard({ report }: { report: ReportDefinition }) {
  const brands = useBrands()
  const facilities = useFacilities({ pageSize: 100, order: 'name,asc', isActiveFilter: true }, report.kind === 'compliance')
  const [choices, setChoices] = useState<ReportChoices>({ asOf: today(), days: report.kind === 'expirations' ? 90 : 30, brandId: '', facilityId: '' })
  const [busy, setBusy] = useState<ReportFormat | null>(null)
  const [failure, setFailure] = useState<unknown>(null)
  const set = (patch: Partial<ReportChoices>) => setChoices((c) => ({ ...c, ...patch }))
  const id = `report-${report.key}`

  async function run(format: ReportFormat) {
    setBusy(format)
    setFailure(null)
    try {
      await downloadReport(report.path, reportFileName(report, format, today()), reportQuery(report, choices, format, today()))
    } catch (e) {
      setFailure(e)
    } finally {
      setBusy(null)
    }
  }

  return (
    <section className="card" aria-labelledby={`${id}-title`}>
      <h2 id={`${id}-title`}>{report.title}</h2>
      <p className="muted">{report.description}</p>
      <div className="form-grid">
        {report.kind === 'compliance' && (
          <>
            <label className="inline-field">
              As of
              <input type="date" value={choices.asOf} max={today()} onChange={(e) => set({ asOf: e.target.value })} />
            </label>
            <label className="inline-field">
              Brand
              <select value={choices.brandId} onChange={(e) => set({ brandId: e.target.value })}>
                <option value="">All brands</option>
                {(brands.data?.items ?? []).map((b) => (
                  <option key={b.brandId} value={b.brandId}>
                    {b.name}
                  </option>
                ))}
              </select>
            </label>
            <label className="inline-field">
              Facility
              <select value={choices.facilityId} onChange={(e) => set({ facilityId: e.target.value })}>
                <option value="">All facilities</option>
                {(facilities.data?.items ?? []).map((f) => (
                  <option key={f.facilityId} value={f.facilityId}>
                    {f.name}
                  </option>
                ))}
              </select>
            </label>
          </>
        )}
        {report.kind !== 'compliance' && (
          <label className="inline-field">
            {report.kind === 'expirations' ? 'Within the next' : 'Over the last'}
            <select value={choices.days} onChange={(e) => set({ days: Number(e.target.value) })}>
              {(report.kind === 'expirations' ? EXPIRY_CHOICES : WINDOW_CHOICES).map((d) => (
                <option key={d} value={d}>
                  {d} days
                </option>
              ))}
            </select>
          </label>
        )}
      </div>
      {failure ? <ErrorNotice error={failure} /> : null}
      <div className="row end" style={{ marginTop: '0.75rem' }}>
        <button type="button" className="btn small" disabled={busy !== null} onClick={() => void run('Csv')}>
          {busy === 'Csv' ? 'Preparing…' : 'Download CSV'}
        </button>
        <button type="button" className="btn small primary" disabled={busy !== null} onClick={() => void run('Pdf')}>
          {busy === 'Pdf' ? 'Preparing…' : 'Download PDF'}
        </button>
      </div>
    </section>
  )
}

function RecentExports() {
  const exports = useReportExports({ pageSize: 15, order: 'exportedTimestamp,desc' })
  return (
    <section aria-labelledby="recent-exports">
      <h2 id="recent-exports" style={{ marginBottom: '0.6rem' }}>Recent exports</h2>
      {exports.isPending ? (
        <SkeletonTable columns={[{ header: 'When' }, { header: 'Report' }, { header: 'By' }, { header: 'Rows' }, { header: 'File fingerprint' }]} rows={4} label="Loading recent exports" />
      ) : exports.isError ? (
        <ErrorNotice error={exports.error} onRetry={() => exports.refetch()} />
      ) : exports.data.items.length === 0 ? (
        <Empty>Nothing has been exported yet.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="visually-hidden">The most recent files downloaded, newest first</caption>
            <thead>
              <tr>
                <th scope="col">When</th>
                <th scope="col">Report</th>
                <th scope="col">By</th>
                <th scope="col">Rows</th>
                <th scope="col">File fingerprint</th>
              </tr>
            </thead>
            <tbody>
              {exports.data.items.map((x) => (
                <tr key={x.exportId}>
                  <td className="nowrap">{formatDateTime(x.exportedTimestamp)}</td>
                  <td>
                    {x.fileName}
                  </td>
                  <td>{x.staffName}</td>
                  <td>{x.rowCount ?? '—'}</td>
                  <td className="mono small" title={x.fileSha256}>{x.fileSha256.slice(0, 12)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

/** Audit-ready reports for Joint Commission, facility and payer audits. Every download is written to the export log. */
export default function ReportsPage() {
  const me = useMe()
  return (
    <div className="stack">
      <PageHead title="Reports" subtitle="Audit-ready reports for Joint Commission, facility and payer audits. Each file you download is logged with a fingerprint of its contents." />
      <div className="stack">
        {REPORTS.map((r) => (
          <ReportCard key={r.key} report={r} />
        ))}
      </div>
      {can(me, 'StaffView') && <RecentExports />}
    </div>
  )
}
