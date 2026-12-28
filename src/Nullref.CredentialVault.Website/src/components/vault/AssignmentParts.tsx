import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { StatusBadge } from '../StatusBadge'
import { Dialog, ErrorNotice, Field, fieldError, useSubmitOnce } from '../ui'
import { useMe } from '../../auth/auth'
import { formatDate, fullName, textOrNull, typeLabel } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useClinicians, useCreateAssignment, useFacilities, useRequirementSets, useUpdateAssignment } from '../../lib/queries'
import { ASSIGNMENT_STATUS, GAP_KIND, READINESS_STATUS } from '../../lib/status'
import type { Assignment, AssignmentChecklistItem, AssignmentStatus, ReadinessStatus } from '../../lib/types'

export function ReadinessBadge({ status }: { status: ReadinessStatus }) {
  return <StatusBadge display={READINESS_STATUS[status] ?? READINESS_STATUS.Unknown} />
}

/** "Mar 3 to Jun 2" for an assignment's dates. */
export function dateSpan(a: { startDate: string; endDate: string }): string {
  return `${formatDate(a.startDate)} to ${formatDate(a.endDate)}`
}

/** What one requirement line needs and what the clinician has for it. Met lines show a tick, not a badge of their own. */
export function AssignmentChecklist({ items, caption }: { items: AssignmentChecklistItem[]; caption: string }) {
  if (items.length === 0) return <p className="muted">This requirement set has no lines.</p>
  return (
    <div className="table-wrap">
      <table className="data">
        <caption className="visually-hidden">{caption}</caption>
        <thead>
          <tr>
            <th scope="col">Requirement</th>
            <th scope="col">Credential on file</th>
            <th scope="col">Status</th>
            <th scope="col">Lapses</th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.requirementItemId}>
              <td>
                {item.name}
                <div className="muted small">
                  {item.isOptional ? 'Optional' : 'Required'}
                  {item.mustBeVerified ? ', must be verified' : ''}
                  {item.mustBeValidThroughAssignmentEnd ? ', valid through the end' : ''}
                </div>
              </td>
              <td>
                {item.credentialId ? (
                  <>
                    {item.credentialNumber ?? typeLabel(item.credentialType)}
                    {item.credentialStatus && <div className="muted small">{item.credentialStatus}</div>}
                    {item.matchNote && <div className="muted small">{item.matchNote}</div>}
                  </>
                ) : (
                  <span className="muted">None</span>
                )}
              </td>
              <td>
                {item.gap && item.gap !== 'Unknown' ? (
                  <>
                    <StatusBadge display={GAP_KIND[item.gap]} />
                    {item.gapText && <div className="muted small">{item.gapText}</div>}
                  </>
                ) : (
                  <StatusBadge display={{ label: 'Met', tone: 'good', glyph: '✓' }} />
                )}
              </td>
              <td className="nowrap">{formatDate(item.credentialExpiryDate)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export interface AssignmentFormProps {
  /** Fix the clinician (from their record). */
  clinicianId?: string
  /** Fix the facility (from its page). */
  facilityId?: string
  /** Edit this one instead of creating. */
  assignment?: Assignment
  onClose: () => void
  onSaved?: (a: Assignment) => void
}

/** Create or edit an assignment. Bill rate and hours are offered only to a seat that may see rates. */
export function AssignmentFormDialog({ clinicianId, facilityId, assignment, onClose, onSaved }: AssignmentFormProps) {
  const me = useMe()
  const once = useSubmitOnce()
  const create = useCreateAssignment()
  const update = useUpdateAssignment()
  const editing = assignment !== undefined
  const mutation = editing ? update : create
  const showRates = can(me, 'AssignmentRates')

  const [clinician, setClinician] = useState(assignment?.clinicianId ?? clinicianId ?? '')
  const [facility, setFacility] = useState(assignment?.facilityId ?? facilityId ?? '')
  const [setId, setSetId] = useState(assignment?.requirementSetId ?? '')
  const [unit, setUnit] = useState(assignment?.unit ?? '')
  const [start, setStart] = useState(assignment?.startDate ?? '')
  const [end, setEnd] = useState(assignment?.endDate ?? '')
  const [status, setStatus] = useState<AssignmentStatus>(assignment?.status ?? 'Pending')
  const [rate, setRate] = useState(assignment?.billRateHourly?.toString() ?? '')
  const [hours, setHours] = useState(assignment?.hoursPerWeek?.toString() ?? '')

  const clinicians = useClinicians({ pageSize: 100, order: 'lastName,asc', isActiveFilter: true })
  const facilities = useFacilities({ pageSize: 100, order: 'name,asc', isActiveFilter: true })
  const own = useRequirementSets({ facilityId: facility, isActiveFilter: true, pageSize: 100 }, !!facility)
  const library = useRequirementSets({ libraryFilter: true, isActiveFilter: true, pageSize: 100 })
  const sets = [...(own.data?.items ?? []).filter((s) => !s.isLibrary), ...(library.data?.items ?? [])]

  function submit(event: FormEvent) {
    event.preventDefault()
    const common = {
      requirementSetId: setId,
      unit: textOrNull(unit),
      startDate: start,
      endDate: end,
      ...(showRates ? { billRateHourly: rate.trim() ? Number(rate) : null, hoursPerWeek: hours.trim() ? Number(hours) : null } : {}),
    }
    const done = (saved: Assignment) => {
      onSaved?.(saved)
      onClose()
    }
    if (assignment) {
      once((release) => update.mutate({ assignmentId: assignment.assignmentId, status, ...common }, { onSuccess: done, onSettled: release }))
    } else {
      once((release) => create.mutate({ clinicianId: clinician, facilityId: facility, ...common }, { onSuccess: done, onSettled: release }))
    }
  }

  return (
    <Dialog title={editing ? 'Edit assignment' : 'New assignment'} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        {editing ? (
          <p>
            <strong>{fullName(assignment.clinicianFirstName, assignment.clinicianLastName)}</strong> at <strong>{assignment.facilityName}</strong>
          </p>
        ) : (
          <div className="form-grid">
            <Field label="Clinician" error={fieldError(mutation.error, 'clinicianId')}>
              {(props) => (
                <select {...props} value={clinician} disabled={!!clinicianId} onChange={(e) => setClinician(e.target.value)}>
                  <option value="">Choose a clinician</option>
                  {(clinicians.data?.items ?? []).map((c) => (
                    <option key={c.clinicianId} value={c.clinicianId}>
                      {fullName(c.firstName, c.lastName)}
                    </option>
                  ))}
                </select>
              )}
            </Field>
            <Field label="Facility" error={fieldError(mutation.error, 'facilityId')}>
              {(props) => (
                <select
                  {...props}
                  value={facility}
                  disabled={!!facilityId}
                  onChange={(e) => {
                    setFacility(e.target.value)
                    setSetId('')
                  }}
                >
                  <option value="">Choose a facility</option>
                  {(facilities.data?.items ?? []).map((f) => (
                    <option key={f.facilityId} value={f.facilityId}>
                      {f.name} ({f.state})
                    </option>
                  ))}
                </select>
              )}
            </Field>
          </div>
        )}
        <Field label="Requirements" hint="The facility's own set, or one from the library." error={fieldError(mutation.error, 'requirementSetId')}>
          {(props) => (
            <select {...props} value={setId} onChange={(e) => setSetId(e.target.value)}>
              <option value="">Choose a requirement set</option>
              {sets.map((s) => (
                <option key={s.requirementSetId} value={s.requirementSetId}>
                  {s.name}
                  {s.isLibrary ? ' (library)' : ''}
                </option>
              ))}
            </select>
          )}
        </Field>
        <div className="form-grid">
          <Field label="Start date" error={fieldError(mutation.error, 'startDate')}>
            {(props) => <input {...props} type="date" value={start} onChange={(e) => setStart(e.target.value)} />}
          </Field>
          <Field label="End date" error={fieldError(mutation.error, 'endDate')}>
            {(props) => <input {...props} type="date" value={end} onChange={(e) => setEnd(e.target.value)} />}
          </Field>
          <Field label="Unit" error={fieldError(mutation.error, 'unit')}>
            {(props) => <input {...props} type="text" maxLength={100} value={unit} onChange={(e) => setUnit(e.target.value)} />}
          </Field>
          {editing && (
            <Field label="Status" error={fieldError(mutation.error, 'status')}>
              {(props) => (
                <select {...props} value={status} onChange={(e) => setStatus(e.target.value as AssignmentStatus)}>
                  {(Object.keys(ASSIGNMENT_STATUS) as AssignmentStatus[])
                    .filter((s) => s !== 'Unknown')
                    .map((s) => (
                      <option key={s} value={s}>
                        {ASSIGNMENT_STATUS[s]}
                      </option>
                    ))}
                </select>
              )}
            </Field>
          )}
          {showRates && (
            <>
              <Field label="Bill rate per hour" error={fieldError(mutation.error, 'billRateHourly')}>
                {(props) => <input {...props} type="number" min={0} step="0.01" value={rate} onChange={(e) => setRate(e.target.value)} />}
              </Field>
              <Field label="Hours per week" error={fieldError(mutation.error, 'hoursPerWeek')}>
                {(props) => <input {...props} type="number" min={0} step="0.5" value={hours} onChange={(e) => setHours(e.target.value)} />}
              </Field>
            </>
          )}
        </div>
        {mutation.error ? <ErrorNotice error={mutation.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={mutation.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={mutation.isPending}>
            {mutation.isPending ? 'Saving…' : editing ? 'Save changes' : 'Create assignment'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}

/** A compact list of assignments with readiness, for a clinician or a facility. */
export function AssignmentList({ items, showClinician, showFacility }: { items: Assignment[]; showClinician?: boolean; showFacility?: boolean }) {
  return (
    <div className="table-wrap">
      <table className="data">
        <thead>
          <tr>
            {showClinician && <th scope="col">Clinician</th>}
            {showFacility && <th scope="col">Facility</th>}
            <th scope="col">Dates</th>
            <th scope="col">Status</th>
            <th scope="col">Readiness</th>
          </tr>
        </thead>
        <tbody>
          {items.map((a) => (
            <tr key={a.assignmentId}>
              {showClinician && (
                <td>
                  <Link to={`/staff/assignments/${a.assignmentId}`}>{fullName(a.clinicianFirstName, a.clinicianLastName)}</Link>
                </td>
              )}
              {showFacility && (
                <td>
                  <Link to={`/staff/assignments/${a.assignmentId}`}>{a.facilityName}</Link>
                  {a.unit && <div className="muted small">{a.unit}</div>}
                </td>
              )}
              <td className="nowrap">{dateSpan(a)}</td>
              <td>{ASSIGNMENT_STATUS[a.status]}</td>
              <td>
                <ReadinessBadge status={a.readinessStatus} />
                {a.gapCount > 0 && <div className="muted small">{a.gapCount === 1 ? '1 gap' : `${a.gapCount} gaps`}</div>}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
