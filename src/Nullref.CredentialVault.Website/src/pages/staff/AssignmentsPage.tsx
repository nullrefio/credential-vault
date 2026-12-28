import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { Empty, ErrorNotice, PageHead, Pager } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { AssignmentFormDialog, ReadinessBadge, dateSpan } from '../../components/vault/AssignmentParts'
import { useMe } from '../../auth/auth'
import { fullName } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useAssignments } from '../../lib/queries'
import { ASSIGNMENT_STATUS, OPEN_ASSIGNMENT_STATUSES } from '../../lib/status'
import type { ReadinessStatus } from '../../lib/types'

const PAGE_SIZE = 25
type Chip = 'all' | 'notReady' | 'atRisk' | 'soon'

const CHIPS: { key: Chip; label: string }[] = [
  { key: 'all', label: 'All open' },
  { key: 'notReady', label: 'Not ready' },
  { key: 'atRisk', label: 'At risk' },
  { key: 'soon', label: 'Starting in 14 days' },
]

/** Every open assignment with its readiness. The chip and page live in the address. */
export default function AssignmentsPage() {
  const me = useMe()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? '1') || 1
  const chip = CHIPS.find((c) => c.key === params.get('show'))?.key ?? 'all'
  const [adding, setAdding] = useState(false)
  const set = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    if (key !== 'page') next.delete('page')
    setParams(next, { replace: true })
  }

  const readiness: ReadinessStatus[] | undefined = chip === 'notReady' ? ['NotReady'] : chip === 'atRisk' ? ['AtRisk'] : chip === 'soon' ? ['NotReady', 'AtRisk'] : undefined
  const assignments = useAssignments({
    pageNumber: page,
    pageSize: PAGE_SIZE,
    order: 'startDate,asc',
    statusFilter: [...OPEN_ASSIGNMENT_STATUSES],
    readinessFilter: readiness,
    startsWithinDays: chip === 'soon' ? 14 : undefined,
  })

  return (
    <>
      <PageHead
        title="Assignments"
        subtitle="Who is going where, and whether their file is ready."
        actions={
          can(me, 'AssignmentEdit') && (
            <button type="button" className="btn primary" onClick={() => setAdding(true)}>
              New assignment
            </button>
          )
        }
      />
      <div className="status-counts" role="group" aria-label="Filter assignments">
        {CHIPS.map((c) => (
          <button key={c.key} type="button" aria-pressed={chip === c.key} onClick={() => set('show', c.key === 'all' ? '' : c.key)}>
            {c.label}
          </button>
        ))}
      </div>

      {assignments.isPending || assignments.isPlaceholderData ? (
        <SkeletonTable
          rows={6}
          label="Loading assignments"
          columns={[{ header: 'Clinician' }, { header: 'Facility', cell: 'two-line' }, { header: 'Dates' }, { header: 'Status' }, { header: 'Readiness', cell: 'badge' }]}
        />
      ) : assignments.isError ? (
        <ErrorNotice error={assignments.error} onRetry={() => assignments.refetch()} />
      ) : assignments.data.items.length === 0 ? (
        <Empty>No assignments match.</Empty>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th scope="col">Clinician</th>
                  <th scope="col">Facility</th>
                  <th scope="col">Dates</th>
                  <th scope="col">Status</th>
                  <th scope="col">Readiness</th>
                  <th scope="col">Gaps</th>
                </tr>
              </thead>
              <tbody>
                {assignments.data.items.map((a) => (
                  <tr key={a.assignmentId}>
                    <td>
                      <Link to={`/staff/assignments/${a.assignmentId}`}>{fullName(a.clinicianFirstName, a.clinicianLastName)}</Link>
                    </td>
                    <td>
                      {a.facilityName}
                      <div className="muted small">
                        {a.facilityState}
                        {a.unit ? ` · ${a.unit}` : ''}
                      </div>
                    </td>
                    <td className="nowrap">{dateSpan(a)}</td>
                    <td>{ASSIGNMENT_STATUS[a.status]}</td>
                    <td>
                      <ReadinessBadge status={a.readinessStatus} />
                    </td>
                    <td>{a.gapCount}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={assignments.data.totalPages} onPage={(p) => set('page', String(p))} />
        </>
      )}
      {adding && <AssignmentFormDialog onClose={() => setAdding(false)} onSaved={(a) => navigate(`/staff/assignments/${a.assignmentId}`)} />}
    </>
  )
}
