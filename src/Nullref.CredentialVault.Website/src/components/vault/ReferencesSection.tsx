import { useState, type FormEvent } from 'react'
import { StatusBadge } from '../StatusBadge'
import { Dialog, Empty, ErrorNotice, Field, fieldError } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { formatDateTime } from '../../lib/format'
import { useMessages, useReferences, useRequestReference, useVerifyReference } from '../../lib/queries'
import { MESSAGE_STATUS } from '../../lib/status'
import { REFERENCE_STATUS } from '../../lib/status'

export function ReferencesSection({
  clinicianId,
  canRequest,
  canVerify,
  canSeeMessages = false,
}: {
  clinicianId: string
  canRequest: boolean
  canVerify: boolean
  /** Whether to show "Sent ... Delivered" under each request (needs the message permission). */
  canSeeMessages?: boolean
}) {
  const references = useReferences(clinicianId)
  // The emails to referees carry the request's id, so each request can show what became of its email.
  const sent = useMessages({ relatedEntityType: 'ReferenceRequest', pageSize: 100, order: 'queuedTimestamp,desc' }, canSeeMessages)
  const emailFor = (id: string) => sent.data?.items.find((m) => m.relatedEntityId === id)
  const verify = useVerifyReference(clinicianId)
  const [requesting, setRequesting] = useState(false)

  return (
    <section aria-labelledby="references-heading">
      <div className="row between">
        <h2 id="references-heading">References</h2>
        {canRequest && (
          <button type="button" className="btn primary" onClick={() => setRequesting(true)}>
            Request a reference
          </button>
        )}
      </div>
      {verify.error ? <ErrorNotice error={verify.error} /> : null}

      {references.isPending ? (
        <SkeletonTable
          rows={3}
          label="Loading references"
          columns={[{ header: 'Referee', cell: 'two-line' }, { header: 'Status', cell: 'badge' }, { header: 'Requested', cell: 'date' }, { header: 'Answer', cell: 'two-line' }, { header: '', cell: 'actions' }]}
        />
      ) : references.isError ? (
        <ErrorNotice error={references.error} onRetry={() => references.refetch()} />
      ) : references.data.items.length === 0 ? (
        <Empty>No references requested.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">Referee</th>
                <th scope="col">Status</th>
                <th scope="col">Requested</th>
                <th scope="col">Answer</th>
                <th scope="col">
                  <span className="visually-hidden">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {references.data.items.map((r) => (
                <tr key={r.referenceRequestId}>
                  <td>
                    {r.refereeName}
                    <div className="muted small">{r.refereeEmail}</div>
                  </td>
                  <td>
                    <StatusBadge display={REFERENCE_STATUS[r.status]} />
                  </td>
                  <td className="nowrap">
                    {formatDateTime(r.requestedTimestamp)}
                    {r.status === 'Requested' && <div className="muted small">Link open until {formatDateTime(r.expiresTimestamp)}</div>}
                    {emailFor(r.referenceRequestId) && (
                      <div className="muted small">
                        Email {MESSAGE_STATUS[emailFor(r.referenceRequestId)!.status].label.toLowerCase()} {formatDateTime(emailFor(r.referenceRequestId)!.queuedTimestamp)}
                      </div>
                    )}
                  </td>
                  <td>
                    {r.response ? (
                      <>
                        {r.response.rating ? `${r.response.rating}/5` : ''}
                        {r.response.wouldRecommend === true ? ' \u00b7 would recommend' : r.response.wouldRecommend === false ? ' \u00b7 would not recommend' : ''}
                        {r.response.relationship && <div className="muted small">{r.response.relationship}{r.response.howLong ? `, ${r.response.howLong}` : ''}</div>}
                        {r.response.comments && <div className="small">{r.response.comments}</div>}
                      </>
                    ) : (
                      '\u2014'
                    )}
                  </td>
                  <td className="actions">
                    {canVerify && r.status === 'Received' && (
                      <button type="button" className="btn small" disabled={verify.isPending} onClick={() => verify.mutate(r.referenceRequestId)}>
                        Mark verified
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {requesting && <RequestDialog clinicianId={clinicianId} onClose={() => setRequesting(false)} />}
    </section>
  )
}

function RequestDialog({ clinicianId, onClose }: { clinicianId: string; onClose: () => void }) {
  const request = useRequestReference()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')

  function submit(event: FormEvent) {
    event.preventDefault()
    request.mutate({ clinicianId, refereeName: name.trim(), refereeEmail: email.trim() }, { onSuccess: onClose })
  }

  return (
    <Dialog title="Request a reference" onClose={onClose}>
      <p className="muted small">The referee gets an email with a private link that works for 14 days.</p>
      <form onSubmit={submit} noValidate>
        <Field label="Referee name" error={fieldError(request.error, 'refereeName')}>
          {(props) => <input {...props} type="text" value={name} maxLength={200} onChange={(e) => setName(e.target.value)} required />}
        </Field>
        <Field label="Referee email" error={fieldError(request.error, 'refereeEmail')}>
          {(props) => <input {...props} type="email" value={email} maxLength={254} onChange={(e) => setEmail(e.target.value)} required />}
        </Field>
        {request.error ? <ErrorNotice error={request.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={request.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={request.isPending || !name.trim() || !email.trim()}>
            {request.isPending ? 'Sending\u2026' : 'Send request'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
