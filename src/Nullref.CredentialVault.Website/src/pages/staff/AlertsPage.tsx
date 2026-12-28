import { Link, useSearchParams } from 'react-router-dom'
import { StatusBadge } from '../../components/StatusBadge'
import { Empty, ErrorNotice, PageHead, Pager } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { formatDateTime, fullName } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useAcknowledgeAlert, useAlerts } from '../../lib/queries'
import { ALERT_TYPE } from '../../lib/status'
import type { AlertType } from '../../lib/types'

const PAGE_SIZE = 25

export default function AlertsPage() {
  const me = useMe()
  // Page, filter and the acknowledged toggle live in the address, so a reload, the back button and a link all keep them.
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? '1') || 1
  const includeAcknowledged = params.get('acknowledged') === '1'
  const type = params.get('type') as AlertType | null
  const set = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    if (key !== 'page') next.delete('page')
    setParams(next, { replace: true })
  }
  const alerts = useAlerts({
    pageNumber: page,
    pageSize: PAGE_SIZE,
    includeAcknowledged,
    typeFilter: type && type in ALERT_TYPE ? [type] : undefined,
    order: 'raisedTimestamp,desc',
  })
  const acknowledge = useAcknowledgeAlert()

  return (
    <>
      <PageHead title="Alerts" subtitle="Raised by the nightly checks. Acknowledging an alert hides it; the check can raise it again if the problem comes back." />
      <div className="row filters">
        <label className="row filter-check">
          <input type="checkbox" checked={includeAcknowledged} onChange={(e) => set('acknowledged', e.target.checked ? '1' : '')} />
          <span>
            Show acknowledged alerts
            <span className="muted small">Also list alerts someone has already acknowledged. Off, only open alerts are shown.</span>
          </span>
        </label>
        <label>
          <span className="visually-hidden">Type of alert</span>
          <select value={type ?? ''} onChange={(e) => set('type', e.target.value)}>
            <option value="">All types</option>
            {(Object.keys(ALERT_TYPE) as AlertType[]).map((t) => (
              <option key={t} value={t}>
                {ALERT_TYPE[t].label}
              </option>
            ))}
          </select>
        </label>
      </div>
      {acknowledge.error ? <ErrorNotice error={acknowledge.error} /> : null}
      {alerts.isPending || alerts.isPlaceholderData ? (
        <SkeletonTable
          rows={8}
          label="Loading alerts"
          columns={[{ header: 'Alert', cell: 'two-line' }, { header: 'Clinician' }, { header: 'Raised', cell: 'mono' }, { header: '', cell: 'actions' }]}
        />
      ) : alerts.isError ? (
        <ErrorNotice error={alerts.error} onRetry={() => alerts.refetch()} />
      ) : alerts.data.items.length === 0 ? (
        <Empty>No alerts.</Empty>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th scope="col">Alert</th>
                  <th scope="col">Clinician</th>
                  <th scope="col">Raised</th>
                  <th scope="col">
                    <span className="visually-hidden">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {alerts.data.items.map((a) => (
                  <tr key={a.alertId}>
                    <td>
                      <StatusBadge display={ALERT_TYPE[a.type]} />
                      <div className="small">{a.message}</div>
                      {a.credentialId && (
                        <div className="small">
                          <Link to={`/staff/clinicians/${a.clinicianId}?tab=credentials`}>View credentials</Link>
                        </div>
                      )}
                    </td>
                    <td>
                      <Link to={`/staff/clinicians/${a.clinicianId}`}>{fullName(a.clinicianFirstName, a.clinicianLastName)}</Link>
                    </td>
                    <td className="nowrap">{formatDateTime(a.raisedTimestamp)}</td>
                    <td className="actions">
                      {a.acknowledgedTimestamp ? (
                        <span className="muted small">Acknowledged {formatDateTime(a.acknowledgedTimestamp)}</span>
                      ) : (
                        can(me, 'AlertAcknowledge') && (
                          <button type="button" className="btn small" disabled={acknowledge.isPending} onClick={() => acknowledge.mutate(a.alertId)}>
                            Acknowledge
                          </button>
                        )
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={alerts.data.totalPages} onPage={(p) => set('page', String(p))} />
        </>
      )}
    </>
  )
}
