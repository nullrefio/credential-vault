import { useState } from 'react'
import { Dialog, Empty, ErrorNotice, Field, fieldError } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { StatusBadge } from '../StatusBadge'
import { ATTESTATION_STANDING, CHECKLIST_STATUS, RATING_LABELS } from '../../lib/status'
import { formatDate, formatDateTime } from '../../lib/format'
import { downloadChecklistPdf } from '../../lib/api'
import {
  useAssignChecklist,
  useAttestations,
  useChecklist,
  useChecklistTemplates,
  useChecklists,
  useRequestAttestation,
  useReviewChecklist,
} from '../../lib/queries'
import type { ChecklistAssignment } from '../../lib/types'

/** A clinician's skills checklists and attestations from the staff side: send, see where each stands, review and download. */
export function ChecklistsSection(props: {
  clinicianId: string
  clinicianName: string
  canAssign: boolean
  canReview: boolean
}) {
  const checklists = useChecklists(props.clinicianId)
  const attestations = useAttestations(props.clinicianId)
  const request = useRequestAttestation(props.clinicianId)
  const [assigning, setAssigning] = useState(false)
  const [reviewing, setReviewing] = useState<ChecklistAssignment | null>(null)
  const [requested, setRequested] = useState<string | null>(null)

  return (
    <section aria-labelledby="checklists-heading">
      <div className="row between">
        <h2 id="checklists-heading">Skills checklists</h2>
        {props.canAssign && (
          <button type="button" className="btn primary" onClick={() => setAssigning(true)}>
            Send a checklist
          </button>
        )}
      </div>

      {checklists.isPending ? (
        <SkeletonTable
          columns={[
            { header: 'Checklist' },
            { header: 'Status', cell: 'badge' },
            { header: 'Rated' },
            { header: 'Sent', cell: 'date' },
            { header: '', cell: 'actions' },
          ]}
          rows={2}
          label="Loading checklists"
        />
      ) : checklists.isError ? (
        <ErrorNotice error={checklists.error} onRetry={() => checklists.refetch()} />
      ) : (checklists.data?.items ?? []).length === 0 ? (
        <Empty>No checklist has been sent to {props.clinicianName}.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Skills checklists</caption>
            <thead>
              <tr>
                <th scope="col">Checklist</th>
                <th scope="col">Status</th>
                <th scope="col">Rated</th>
                <th scope="col">Sent</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {checklists.data?.items.map((c) => (
                <tr key={c.checklistAssignmentId}>
                  <td>{c.templateName}</td>
                  <td>
                    <StatusBadge display={CHECKLIST_STATUS[c.status]} />
                  </td>
                  <td>
                    {c.answeredCount} of {c.itemCount}
                  </td>
                  <td>{formatDateTime(c.assignedTimestamp)}</td>
                  <td className="row">
                    {c.status === 'Submitted' && props.canReview && (
                      <button
                        type="button"
                        className="btn small primary"
                        onClick={() => setReviewing(c)}
                      >
                        Review
                      </button>
                    )}
                    {(c.status === 'Submitted' || c.status === 'Reviewed') && (
                      <button
                        type="button"
                        className="btn small"
                        onClick={() =>
                          void downloadChecklistPdf(
                            c.checklistAssignmentId,
                            `${props.clinicianName}-${c.templateName}`,
                          )
                        }
                      >
                        Download PDF
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <h2 id="attestations-heading">Statements and attestations</h2>
      {attestations.isPending ? (
        <SkeletonTable
          columns={[
            { header: 'Statement' },
            { header: 'Status', cell: 'badge' },
            { header: 'Signed', cell: 'date' },
            { header: 'Valid until', cell: 'date' },
            { header: '', cell: 'actions' },
          ]}
          rows={3}
          label="Loading statements"
        />
      ) : attestations.isError ? (
        <ErrorNotice error={attestations.error} onRetry={() => attestations.refetch()} />
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Statements and attestations</caption>
            <thead>
              <tr>
                <th scope="col">Statement</th>
                <th scope="col">Status</th>
                <th scope="col">Signed</th>
                <th scope="col">Valid until</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {attestations.data?.items.map((a) => (
                <tr key={a.attestationTemplateId}>
                  <td>{a.name}</td>
                  <td>
                    <StatusBadge display={ATTESTATION_STANDING[a.standing]} />
                  </td>
                  <td>{a.signedTimestamp ? formatDateTime(a.signedTimestamp) : '—'}</td>
                  <td>{a.expiryDate ? formatDate(a.expiryDate) : '—'}</td>
                  <td>
                    {props.canAssign && a.standing !== 'Signed' && (
                      <button
                        type="button"
                        className="btn small"
                        disabled={request.isPending}
                        onClick={() =>
                          request.mutate(a.attestationTemplateId, {
                            onSuccess: () => setRequested(a.name),
                          })
                        }
                      >
                        Ask to sign
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {requested && (
        <Dialog title="Request sent" onClose={() => setRequested(null)}>
          <p role="status">
            {props.clinicianName} has been asked to sign <strong>{requested}</strong>. They get a message with a link, and the statement shows as signed here once they have.
          </p>
          <div className="dialog-actions">
            <button type="button" className="btn primary" onClick={() => setRequested(null)}>
              OK
            </button>
          </div>
        </Dialog>
      )}
      {request.isError && <ErrorNotice error={request.error} />}

      {assigning && (
        <AssignDialog
          clinicianId={props.clinicianId}
          clinicianName={props.clinicianName}
          onClose={() => setAssigning(false)}
        />
      )}
      {reviewing && <ReviewDialog checklist={reviewing} onClose={() => setReviewing(null)} />}
    </section>
  )
}

function AssignDialog({
  clinicianId,
  clinicianName,
  onClose,
}: {
  clinicianId: string
  clinicianName: string
  onClose: () => void
}) {
  const templates = useChecklistTemplates()
  const assign = useAssignChecklist()
  const [templateId, setTemplateId] = useState('')
  return (
    <Dialog title="Send a skills checklist" onClose={onClose}>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          assign.mutate({ clinicianId, checklistTemplateId: templateId }, { onSuccess: onClose })
        }}
      >
        <p>{clinicianName} gets a message with a link to rate their skills and sign.</p>
        <Field label="Checklist" error={fieldError(assign.error, 'checklistTemplateId')}>
          {(f) => (
            <select {...f} value={templateId} onChange={(e) => setTemplateId(e.target.value)}>
              <option value="">Choose one</option>
              {(templates.data?.items ?? []).map((t) => (
                <option key={t.checklistTemplateId} value={t.checklistTemplateId}>
                  {t.name}
                </option>
              ))}
            </select>
          )}
        </Field>
        {assign.error ? <ErrorNotice error={assign.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={assign.isPending}>
            Cancel
          </button>
          <button
            type="submit"
            className="btn primary"
            disabled={assign.isPending || templateId === ''}
          >
            {assign.isPending ? 'Sending…' : 'Send'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}

function ReviewDialog({
  checklist,
  onClose,
}: {
  checklist: ChecklistAssignment
  onClose: () => void
}) {
  const detail = useChecklist(checklist.checklistAssignmentId)
  const review = useReviewChecklist(checklist.checklistAssignmentId)
  const [note, setNote] = useState('')
  const answers = new Map((detail.data?.answers ?? []).map((a) => [a.itemKey, a]))

  return (
    <Dialog title={`Review ${checklist.templateName}`} onClose={onClose} wide>
      {detail.isPending ? (
        <p>Loading&hellip;</p>
      ) : detail.isError ? (
        <ErrorNotice error={detail.error} onRetry={() => detail.refetch()} />
      ) : (
        <>
          {(detail.data?.sections ?? []).map((s) => (
            <div className="table-wrap">
              <table className="data" key={s.title}>
                <caption>{s.title}</caption>
                <thead>
                  <tr>
                    <th scope="col">Skill</th>
                    <th scope="col">Rating</th>
                    <th scope="col">How often</th>
                  </tr>
                </thead>
                <tbody>
                  {s.items.map((i) => (
                    <tr key={i.key}>
                      <td>{i.text}</td>
                      <td>
                        {answers.get(i.key)?.rating
                          ? `${answers.get(i.key)?.rating} · ${RATING_LABELS[answers.get(i.key)?.rating ?? 0]}`
                          : '—'}
                      </td>
                      <td>{answers.get(i.key)?.frequency ?? '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}
          <Field
            label="Note to the clinician"
            hint="Required when you send it back."
            error={fieldError(review.error, 'note')}
          >
            {(f) => (
              <textarea
                {...f}
                rows={3}
                maxLength={1000}
                value={note}
                onChange={(e) => setNote(e.target.value)}
              />
            )}
          </Field>
          {review.error ? <ErrorNotice error={review.error} /> : null}
          <div className="dialog-actions">
            <button type="button" className="btn" onClick={onClose} disabled={review.isPending}>
              Cancel
            </button>
            <button
              type="button"
              className="btn"
              disabled={review.isPending || note.trim() === ''}
              onClick={() => review.mutate({ accepted: false, note }, { onSuccess: onClose })}
            >
              Send back
            </button>
            <button
              type="button"
              className="btn primary"
              disabled={review.isPending}
              onClick={() =>
                review.mutate({ accepted: true, note: note.trim() || null }, { onSuccess: onClose })
              }
            >
              Accept and put on file
            </button>
          </div>
        </>
      )}
    </Dialog>
  )
}
