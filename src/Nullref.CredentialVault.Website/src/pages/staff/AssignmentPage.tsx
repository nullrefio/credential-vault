import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Dialog, ErrorNotice, Field, fieldError, PageHead, useSubmitOnce } from '../../components/ui'
import { SkeletonText } from '../../components/Skeleton'
import { AssignmentChecklist, AssignmentFormDialog, ReadinessBadge, dateSpan } from '../../components/vault/AssignmentParts'
import { VmsSection } from '../../components/vault/VmsSection'
import { sendSummary } from '../../components/vault/MessageParts'
import { useToast } from '../../components/Toast'
import { useMe } from '../../auth/auth'
import { formatDateTime, fullName } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useAssignment, useBuildAssignmentPacket, useRequestMissingItems } from '../../lib/queries'
import { ASSIGNMENT_STATUS, OPEN_ASSIGNMENT_STATUSES } from '../../lib/status'
import type { Assignment, CreatedPacket } from '../../lib/types'

/** One assignment: its live checklist against the requirement set, and the two things staff do about it. */
export default function AssignmentPage() {
  const { assignmentId = '' } = useParams()
  const me = useMe()
  const toast = useToast()
  const assignment = useAssignment(assignmentId)
  const request = useRequestMissingItems()
  const [editing, setEditing] = useState(false)
  const [packeting, setPacketing] = useState(false)
  const [created, setCreated] = useState<CreatedPacket | null>(null)

  if (assignment.isPending) return <SkeletonText lines={6} label="Loading the assignment" />
  if (assignment.isError) return <ErrorNotice error={assignment.error} onRetry={() => assignment.refetch()} />
  const a = assignment.data
  const name = fullName(a.clinicianFirstName, a.clinicianLastName)
  const open = OPEN_ASSIGNMENT_STATUSES.includes(a.status)
  const canEdit = can(me, 'AssignmentEdit')
  const link = created ? `${window.location.origin}/p/${created.token}` : ''

  return (
    <>
      <p className="small">
        <Link to="/staff/assignments">&larr; Assignments</Link>
      </p>
      <PageHead
        title={`${name} at ${a.facilityName}`}
        subtitle={
          <>
            {dateSpan(a)}
            {a.unit ? ` · ${a.unit}` : ''} &middot; {ASSIGNMENT_STATUS[a.status]}
          </>
        }
        actions={
          <div className="row">
            {canEdit && open && (
              <button type="button" className="btn" onClick={() => setEditing(true)}>
                Edit
              </button>
            )}
            {canEdit && open && (
              <button
                type="button"
                className="btn"
                disabled={request.isPending || a.gapCount === 0}
                onClick={() => request.mutate(a.assignmentId, { onSuccess: (result) => toast(sendSummary(result)) })}
              >
                Request missing items
              </button>
            )}
            {can(me, 'PacketCreate') && (
              <button type="button" className="btn primary" onClick={() => setPacketing(true)}>
                Build packet
              </button>
            )}
          </div>
        }
      />
      {request.error ? <ErrorNotice error={request.error} /> : null}

      {created && (
        <div className="notice good" role="status">
          <p>
            <strong>Packet created.</strong> Copy the link now. For safety it is shown once and cannot be recovered.
          </p>
          <div className="row">
            <input type="text" readOnly value={link} aria-label="Packet link" onFocus={(e) => e.currentTarget.select()} style={{ flex: 1 }} />
            <button type="button" className="btn" onClick={() => void navigator.clipboard.writeText(link)}>
              Copy link
            </button>
          </div>
        </div>
      )}

      <div className="row filters">
        <ReadinessBadge status={a.readinessStatus} />
        <span className="muted small">
          {a.gapCount === 0 ? 'Nothing outstanding' : a.gapCount === 1 ? '1 item outstanding' : `${a.gapCount} items outstanding`} &middot; checked {formatDateTime(a.readinessTimestamp)}
        </span>
      </div>
      <dl className="kv">
        <dt>Clinician</dt>
        <dd>
          <Link to={`/staff/clinicians/${a.clinicianId}`}>{name}</Link>
        </dd>
        <dt>Facility</dt>
        <dd>
          <Link to={`/staff/facilities/${a.facilityId}`}>{a.facilityName}</Link> ({a.facilityState})
        </dd>
        <dt>Requirements</dt>
        <dd>{a.requirementSetName}</dd>
        {a.billRateHourly != null && (
          <>
            <dt>Bill rate</dt>
            <dd>
              ${a.billRateHourly}/hour{a.hoursPerWeek != null ? `, ${a.hoursPerWeek} hours a week` : ''}
            </dd>
          </>
        )}
      </dl>

      <section aria-labelledby="checklist-heading">
        <h2 id="checklist-heading">Requirement checklist</h2>
        <AssignmentChecklist items={a.checklist ?? []} caption={`Requirements for ${name} at ${a.facilityName}`} />
      </section>

      <VmsSection assignment={a} canSubmit={canEdit} open={open} />

      {editing && <AssignmentFormDialog assignment={a} onClose={() => setEditing(false)} />}
      {packeting && <PacketDialog assignment={a} onClose={() => setPacketing(false)} onCreated={setCreated} />}
    </>
  )
}

function PacketDialog({ assignment, onClose, onCreated }: { assignment: Assignment; onClose: () => void; onCreated: (p: CreatedPacket) => void }) {
  const once = useSubmitOnce()
  const build = useBuildAssignmentPacket()
  const [days, setDays] = useState(14)
  const [evidence, setEvidence] = useState(false)

  function submit(event: FormEvent) {
    event.preventDefault()
    once((done) =>
      build.mutate(
        { assignmentId: assignment.assignmentId, expiresInDays: days, includeEvidence: evidence },
        {
          onSuccess: (result) => {
            onCreated(result)
            onClose()
          },
          onSettled: done,
        },
      ),
    )
  }

  return (
    <Dialog title="Build a packet for this assignment" onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <p className="muted small">
          Includes the credentials that meet the requirement set for {assignment.facilityName}. The facility sees live status, not a copy.
        </p>
        <Field label="Link stays open for" error={fieldError(build.error, 'expiresInDays')}>
          {(props) => (
            <select {...props} value={days} onChange={(e) => setDays(Number(e.target.value))}>
              {[7, 14, 30, 60, 90].map((d) => (
                <option key={d} value={d}>
                  {d} days
                </option>
              ))}
            </select>
          )}
        </Field>
        <label className="row">
          <input type="checkbox" checked={evidence} onChange={(e) => setEvidence(e.target.checked)} />
          Include the evidence files
        </label>
        {build.error ? <ErrorNotice error={build.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={build.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={build.isPending}>
            {build.isPending ? 'Building…' : 'Build packet'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
