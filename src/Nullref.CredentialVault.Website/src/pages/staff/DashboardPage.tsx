import { useEffect } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { StatusBadge, CredentialStatusBadge } from '../../components/StatusBadge'
import { Empty, ErrorNotice, PageHead, Tile } from '../../components/ui'
import { SkeletonList, SkeletonTable } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { formatDate, formatDateTime, formatDaysUntil, fullName, typeLabel } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useAcknowledgeAlert, useAlerts, useAssignments, useCredentials, useVerificationQueue } from '../../lib/queries'
import { ALERT_TYPE } from '../../lib/status'

export default function DashboardPage() {
  const me = useMe()
  const canQueue = can(me, 'VerificationView')
  const canAlerts = can(me, 'AlertView')
  const canCreds = can(me, 'CredentialView')
  const canAssignments = can(me, 'AssignmentView')

  const expiring = useCredentials({ expiringWithinDays: 30, pageSize: 8, order: 'expiryDate,asc' }, canCreds)
  const queue = useVerificationQueue({ pageSize: 5 }, canQueue)
  const alerts = useAlerts({ pageSize: 8, order: 'raisedTimestamp,desc' }, canAlerts)
  const hits = useAlerts({ pageSize: 1, typeFilter: ['ExclusionHit'] }, canAlerts)
  const soon = useAssignments(
    { startsWithinDays: 14, readinessFilter: ['NotReady', 'AtRisk'], statusFilter: ['Pending', 'Submitted', 'Confirmed'], pageSize: 1 },
    canAssignments,
  )
  const acknowledge = useAcknowledgeAlert()

  // The "Expiring" figure links to the list of those credentials further down this page.
  const { hash } = useLocation()
  useEffect(() => {
    if (hash && expiring.data) document.getElementById(hash.slice(1))?.scrollIntoView({ block: 'start' })
  }, [hash, expiring.data])

  return (
    <>
      <PageHead title="Dashboard" subtitle="What needs a person today." />

      <div className="tiles">
        {canCreds && <Tile to="/staff#expiring-heading" value={expiring.data?.totalItems ?? '\u2014'} loading={expiring.isPending} label="Expiring in 30 days" tone="warn" />}
        {canAssignments && (
          <Tile to="/staff/assignments?show=soon" value={soon.data?.totalItems ?? '\u2014'} loading={soon.isPending} label="Starting in 14 days, not ready" tone="bad" />
        )}
        {canQueue && <Tile to="/staff/verification" value={queue.data?.totalItems ?? '\u2014'} loading={queue.isPending} label="Waiting for verification" />}
        {canAlerts && <Tile to="/staff/alerts" value={alerts.data?.totalItems ?? '\u2014'} loading={alerts.isPending} label="Open alerts" tone="bad" />}
        {canAlerts && <Tile to="/staff/alerts?type=ExclusionHit" value={hits.data?.totalItems ?? '\u2014'} loading={hits.isPending} label="Exclusion hits" tone="bad" />}
      </div>

      {canAlerts && (
        <section aria-labelledby="alerts-heading">
          <div className="row between">
            <h2 id="alerts-heading">Latest alerts</h2>
            <Link to="/staff/alerts">All alerts</Link>
          </div>
          {alerts.isPending ? (
            <SkeletonList rows={4} badge action label="Loading the latest alerts" />
          ) : alerts.isError ? (
            <ErrorNotice error={alerts.error} onRetry={() => alerts.refetch()} />
          ) : alerts.data.items.length === 0 ? (
            <Empty>Nothing needs attention.</Empty>
          ) : (
            <ul className="plain-list">
              {alerts.data.items.map((a) => (
                <li key={a.alertId} className="row between">
                  <div>
                    <StatusBadge display={ALERT_TYPE[a.type]} />{' '}
                    <Link to={`/staff/clinicians/${a.clinicianId}`}>{fullName(a.clinicianFirstName, a.clinicianLastName)}</Link>
                    <div className="muted small">
                      {a.message} &middot; {formatDateTime(a.raisedTimestamp)}
                    </div>
                  </div>
                  {can(me, 'AlertAcknowledge') && (
                    <button type="button" className="btn small" disabled={acknowledge.isPending} onClick={() => acknowledge.mutate(a.alertId)}>
                      Acknowledge
                    </button>
                  )}
                </li>
              ))}
            </ul>
          )}
          {acknowledge.error ? <ErrorNotice error={acknowledge.error} /> : null}
        </section>
      )}

      {canCreds && (
        <section aria-labelledby="expiring-heading">
          <h2 id="expiring-heading">Expiring soonest</h2>
          {expiring.isPending ? (
            <SkeletonTable
              rows={5}
              label="Loading expiring credentials"
              columns={[{ header: 'Clinician' }, { header: 'Credential' }, { header: 'Expires', cell: 'date' }, { header: 'Status', cell: 'badge' }]}
            />
          ) : expiring.isError ? (
            <ErrorNotice error={expiring.error} onRetry={() => expiring.refetch()} />
          ) : expiring.data.items.length === 0 ? (
            <Empty>Nothing expires in the next 30 days.</Empty>
          ) : (
            <div className="table-wrap">
              <table className="data">
                <thead>
                  <tr>
                    <th scope="col">Clinician</th>
                    <th scope="col">Credential</th>
                    <th scope="col">Expires</th>
                    <th scope="col">Status</th>
                  </tr>
                </thead>
                <tbody>
                  {expiring.data.items.map((c) => (
                    <tr key={c.credentialId}>
                      <td>
                        <Link to={`/staff/clinicians/${c.clinicianId}`}>{fullName(c.clinicianFirstName, c.clinicianLastName)}</Link>
                      </td>
                      <td>{typeLabel(c.type)}{c.issuingState ? ` (${c.issuingState})` : ''}</td>
                      <td className="nowrap">
                        {formatDate(c.expiryDate)}
                        <div className="muted small">{formatDaysUntil(c.daysUntilExpiry)}</div>
                      </td>
                      <td>
                        <CredentialStatusBadge status={c.status} />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}
    </>
  )
}
