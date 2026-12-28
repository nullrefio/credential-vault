import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { CredentialStatusBadge } from '../../components/StatusBadge'
import { VerifyDialog, type VerifyTarget } from '../../components/vault/VerifyDialog'
import { Empty, ErrorNotice, PageHead, Pager } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { formatDate, formatDaysUntil, fullName, typeLabel } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useVerificationQueue } from '../../lib/queries'

const PAGE_SIZE = 25

export default function VerificationQueuePage() {
  const me = useMe()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? '1') || 1
  const setPage = (p: number) => setParams(p > 1 ? { page: String(p) } : {}, { replace: true })
  const queue = useVerificationQueue({ pageNumber: page, pageSize: PAGE_SIZE })
  const [target, setTarget] = useState<VerifyTarget | null>(null)

  return (
    <>
      <PageHead title="Verification queue" subtitle="Credentials nobody has confirmed yet, or where a check disagreed." />
      {queue.isPending || queue.isPlaceholderData ? (
        <SkeletonTable
          rows={8}
          label="Loading the verification queue"
          columns={[
            { header: 'Clinician' },
            { header: 'Credential' },
            { header: 'Number', cell: 'mono' },
            { header: 'Expires', cell: 'date' },
            { header: 'Status', cell: 'badge' },
            { header: '', cell: 'actions' },
          ]}
        />
      ) : queue.isError ? (
        <ErrorNotice error={queue.error} onRetry={() => queue.refetch()} />
      ) : queue.data.items.length === 0 ? (
        <Empty>The queue is empty.</Empty>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th scope="col">Clinician</th>
                  <th scope="col">Credential</th>
                  <th scope="col">Number</th>
                  <th scope="col">Expires</th>
                  <th scope="col">Status</th>
                  <th scope="col">
                    <span className="visually-hidden">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {queue.data.items.map((q) => {
                  const name = fullName(q.clinicianFirstName, q.clinicianLastName)
                  return (
                    <tr key={q.credentialId}>
                      <td>
                        <Link to={`/staff/clinicians/${q.clinicianId}`}>{name}</Link>
                      </td>
                      <td>{typeLabel(q.type)}{q.issuingState ? ` (${q.issuingState})` : ''}</td>
                      <td className="mono">{q.number ?? '\u2014'}</td>
                      <td className="nowrap">
                        {formatDate(q.expiryDate)}
                        {q.expiryDate && <div className="muted small">{formatDaysUntil(q.daysUntilExpiry)}</div>}
                      </td>
                      <td>
                        <CredentialStatusBadge status={q.status} />
                      </td>
                      <td className="actions">
                        <button
                          type="button"
                          className="btn small"
                          onClick={() =>
                            setTarget({
                              credentialId: q.credentialId,
                              clinicianId: q.clinicianId,
                              clinicianName: name,
                              type: q.type,
                              label: [typeLabel(q.type), q.issuingState, q.number].filter(Boolean).join(' '),
                              canTryAutomatic: q.canTryAutomatic,
                            })
                          }
                        >
                          {can(me, 'VerificationPerform') ? 'Verify' : 'History'}
                        </button>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={queue.data.totalPages} onPage={setPage} />
        </>
      )}
      {target && <VerifyDialog target={target} canPerform={can(me, 'VerificationPerform')} onClose={() => setTarget(null)} />}
    </>
  )
}
