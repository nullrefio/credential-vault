import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Empty, ErrorNotice, PageHead } from '../../components/ui'
import { SkeletonText } from '../../components/Skeleton'
import { AssignmentFormDialog, AssignmentList } from '../../components/vault/AssignmentParts'
import { RequirementSetDialog } from '../../components/vault/RequirementSetDialog'
import { useMe } from '../../auth/auth'
import { typeLabel } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useAssignments, useFacility, useRequirementSets } from '../../lib/queries'
import { OPEN_ASSIGNMENT_STATUSES } from '../../lib/status'
import type { RequirementSet } from '../../lib/types'
import { FacilityDialog, VMS_LABEL } from './FacilitiesPage'

/** One facility: its details, its requirement sets with their lines, and who is placed there now. */
export default function FacilityPage() {
  const { facilityId = '' } = useParams()
  const me = useMe()
  const facility = useFacility(facilityId)
  const sets = useRequirementSets({ facilityId, pageSize: 100 })
  const assignments = useAssignments({ facilityId, statusFilter: [...OPEN_ASSIGNMENT_STATUSES], pageSize: 50, order: 'startDate,asc' }, can(me, 'AssignmentView'))
  const [editingFacility, setEditingFacility] = useState(false)
  const [editingSet, setEditingSet] = useState<RequirementSet | 'new' | null>(null)
  const [placing, setPlacing] = useState(false)
  const canEdit = can(me, 'FacilityEdit')

  if (facility.isPending) return <SkeletonText lines={5} label="Loading the facility" />
  if (facility.isError) return <ErrorNotice error={facility.error} onRetry={() => facility.refetch()} />
  const f = facility.data
  const own = (sets.data?.items ?? []).filter((s) => !s.isLibrary)

  return (
    <>
      <p className="small">
        <Link to="/staff/facilities">&larr; Facilities</Link>
      </p>
      <PageHead
        title={f.name}
        subtitle={[f.city, f.state].filter(Boolean).join(', ') + (f.isActive ? '' : ' · Inactive')}
        actions={
          canEdit && (
            <button type="button" className="btn" onClick={() => setEditingFacility(true)}>
              Edit details
            </button>
          )
        }
      />
      <dl className="kv">
        <dt>Vendor management system</dt>
        <dd>
          {VMS_LABEL[f.vmsKind]}
          {f.vmsFacilityCode ? ` (code ${f.vmsFacilityCode})` : ''}
        </dd>
      </dl>

      <section aria-labelledby="sets-heading">
        <div className="row between">
          <h2 id="sets-heading">Requirement sets</h2>
          {canEdit && (
            <button type="button" className="btn primary" onClick={() => setEditingSet('new')}>
              New requirement set
            </button>
          )}
        </div>
        {sets.isPending ? (
          <SkeletonText lines={3} label="Loading requirement sets" />
        ) : sets.isError ? (
          <ErrorNotice error={sets.error} onRetry={() => sets.refetch()} />
        ) : own.length === 0 ? (
          <Empty>This facility has no requirement sets of its own. Copy one from the library.</Empty>
        ) : (
          <div className="stack">
            {own.map((s) => (
              <article key={s.requirementSetId} className="card">
                <div className="row between">
                  <h3>
                    {s.name}
                    {!s.isActive && <span className="muted small"> (not in use)</span>}
                  </h3>
                  {canEdit && (
                    <button type="button" className="btn small" onClick={() => setEditingSet(s)}>
                      Edit {s.name}
                    </button>
                  )}
                </div>
                <ul className="plain-list">
                  {(s.items ?? []).map((i) => (
                    <li key={i.requirementItemId}>
                      {typeLabel(i.credentialType)}
                      {i.subType ? ` ${i.subType}` : ''}
                      {i.isOptional ? ' (optional)' : ''}
                      {i.acceptsCompactLicense ? ' · compact accepted' : ''}
                    </li>
                  ))}
                </ul>
              </article>
            ))}
          </div>
        )}
      </section>

      {can(me, 'AssignmentView') && (
        <section aria-labelledby="placed-heading">
          <div className="row between">
            <h2 id="placed-heading">Current assignments</h2>
            {can(me, 'AssignmentEdit') && (
              <button type="button" className="btn" onClick={() => setPlacing(true)}>
                New assignment
              </button>
            )}
          </div>
          {assignments.isPending ? (
            <SkeletonText lines={3} label="Loading assignments" />
          ) : assignments.isError ? (
            <ErrorNotice error={assignments.error} onRetry={() => assignments.refetch()} />
          ) : assignments.data.items.length === 0 ? (
            <Empty>Nobody is placed here right now.</Empty>
          ) : (
            <AssignmentList items={assignments.data.items} showClinician />
          )}
        </section>
      )}

      {editingFacility && <FacilityDialog facility={f} onClose={() => setEditingFacility(false)} />}
      {editingSet && (
        <RequirementSetDialog facilityId={f.facilityId} set={editingSet === 'new' ? undefined : editingSet} onClose={() => setEditingSet(null)} />
      )}
      {placing && <AssignmentFormDialog facilityId={f.facilityId} onClose={() => setPlacing(false)} />}
    </>
  )
}
