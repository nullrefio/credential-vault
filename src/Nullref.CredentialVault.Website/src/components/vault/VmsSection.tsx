import { ErrorNotice } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { StatusBadge } from '../StatusBadge'
import { formatDateTime } from '../../lib/format'
import { useFacility, useSubmitToVms, useVmsSubmissions } from '../../lib/queries'
import { VMS_STATUS } from '../../lib/status'
import type { Assignment } from '../../lib/types'

/**
 * Sends a cleared clinician's packet to the facility's vendor management system and follows its answer. The button is there only when the
 * facility has a system, and works only when the assignment is Ready.
 */
export function VmsSection({ assignment, canSubmit, open }: { assignment: Assignment; canSubmit: boolean; open: boolean }) {
  const facility = useFacility(assignment.facilityId)
  const hasVms = !!facility.data && facility.data.vmsKind !== 'None' && facility.data.vmsKind !== 'Unknown'
  const submissions = useVmsSubmissions(assignment.assignmentId, hasVms)
  const submit = useSubmitToVms()
  const rows = submissions.data?.items ?? []
  const live = rows.some((s) => s.status === 'Submitted' || s.status === 'Accepted')
  const ready = assignment.readinessStatus === 'Ready'

  if (facility.isPending) return null
  if (!hasVms)
    return (
      <section aria-labelledby="vms-heading">
        <h2 id="vms-heading">Vendor management system</h2>
        <p className="muted">This facility has no vendor management system set up. Add one in the facility&rsquo;s details.</p>
      </section>
    )

  return (
    <section aria-labelledby="vms-heading">
      <div className="integration-head">
        <h2 id="vms-heading">Vendor management system</h2>
        {canSubmit && open && (
          <button type="button" className="btn primary" disabled={!ready || live || submit.isPending} onClick={() => submit.mutate(assignment.assignmentId)}>
            {submit.isPending ? 'Submitting…' : 'Submit to VMS'}
          </button>
        )}
      </div>
      <p className="muted small">
        {live
          ? 'This packet is with the facility’s system.'
          : ready
            ? `Sends the packet to ${assignment.facilityName}’s system (code ${facility.data?.vmsFacilityCode ?? 'not set'}).`
            : 'Available when the assignment is Ready: everything the facility asks for must be on file and verified.'}
      </p>
      {submit.isError && <ErrorNotice error={submit.error} />}
      {submissions.isPending ? (
        <SkeletonTable rows={1} label="Loading submissions" columns={[{ header: 'Sent' }, { header: 'Status', cell: 'badge' }, { header: 'Reference' }, { header: 'Note' }]} />
      ) : submissions.isError ? (
        <ErrorNotice error={submissions.error} onRetry={() => submissions.refetch()} />
      ) : rows.length === 0 ? (
        <p className="muted">Nothing has been submitted yet.</p>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Submissions to the vendor management system</caption>
            <thead>
              <tr>
                <th scope="col">Sent</th>
                <th scope="col">Status</th>
                <th scope="col">Reference</th>
                <th scope="col">History</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((s) => (
                <tr key={s.vmsSubmissionId}>
                  <td>{formatDateTime(s.submittedTimestamp)}</td>
                  <td>
                    <StatusBadge display={VMS_STATUS[s.status] ?? VMS_STATUS.Unknown} />
                    {s.note && <div className="muted small">{s.note}</div>}
                  </td>
                  <td className="mono">{s.reference ?? 'None'}</td>
                  <td>
                    <ol className="plain-list small">
                      {(s.history ?? []).map((h, i) => (
                        <li key={i}>
                          {VMS_STATUS[h.status]?.label ?? h.status} &middot; {formatDateTime(h.at)}
                        </li>
                      ))}
                    </ol>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
