import { useState } from 'react'
import { Empty, ErrorNotice } from '../ui'
import { SkeletonText } from '../Skeleton'
import { AssignmentFormDialog, AssignmentList } from './AssignmentParts'
import { useAssignments } from '../../lib/queries'

/** A clinician's assignments, newest first, on their record. */
export function AssignmentsSection({ clinicianId, canAdd }: { clinicianId: string; canAdd: boolean }) {
  const assignments = useAssignments({ clinicianId, pageSize: 50, order: 'startDate,desc' })
  const [adding, setAdding] = useState(false)
  return (
    <section aria-labelledby="assignments-heading">
      <div className="row between">
        <h2 id="assignments-heading">Assignments</h2>
        {canAdd && (
          <button type="button" className="btn primary" onClick={() => setAdding(true)}>
            New assignment
          </button>
        )}
      </div>
      {assignments.isPending ? (
        <SkeletonText lines={3} label="Loading assignments" />
      ) : assignments.isError ? (
        <ErrorNotice error={assignments.error} onRetry={() => assignments.refetch()} />
      ) : assignments.data.items.length === 0 ? (
        <Empty>No assignments yet.</Empty>
      ) : (
        <AssignmentList items={assignments.data.items} showFacility />
      )}
      {adding && <AssignmentFormDialog clinicianId={clinicianId} onClose={() => setAdding(false)} />}
    </section>
  )
}
