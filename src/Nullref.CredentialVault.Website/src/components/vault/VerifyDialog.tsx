import { useState, type FormEvent } from 'react'
import { StatusBadge } from '../StatusBadge'
import { Dialog, Empty, ErrorNotice, Field, fieldError } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { dateOrNull, formatDateTime, textOrNull, typeLabel } from '../../lib/format'
import { useDocuments, useRecordVerification, useRunAutomaticCheck, useVerificationHistory } from '../../lib/queries'
import { MANUAL_OUTCOMES, VERIFICATION_STATUS, sourceLabel } from '../../lib/status'
import type { CredentialType, VerificationStatus } from '../../lib/types'

export interface VerifyTarget {
  credentialId: string
  clinicianId: string
  clinicianName: string
  type: CredentialType
  label: string
  /** True when an automated source can check this kind of credential (a state license for a clinician with an NPI). */
  canTryAutomatic: boolean
  /** A nurse license: the check runs through Nursys, which covers every state. */
  viaNursys?: boolean
}

/**
 * The verification workspace for one credential: its history, the automated check where one exists, and the manual
 * record. Without `canPerform` it is a read-only history (a clinician looking at their own credential).
 */
export function VerifyDialog({ target, canPerform, onClose }: { target: VerifyTarget; canPerform: boolean; onClose: () => void }) {
  const history = useVerificationHistory(target.credentialId)
  const documents = useDocuments(target.clinicianId)
  const automatic = useRunAutomaticCheck()
  const record = useRecordVerification()

  const [status, setStatus] = useState<VerificationStatus>('Verified')
  const [evidence, setEvidence] = useState('')
  const [notes, setNotes] = useState('')
  const [observedExpiry, setObservedExpiry] = useState('')

  // Evidence for a credential: its own files first, then the clinician's unattached ones.
  const files = documents.data?.items ?? []
  const needsEvidence = status === 'Verified'

  function submit(event: FormEvent) {
    event.preventDefault()
    record.mutate(
      {
        credentialId: target.credentialId,
        status,
        evidenceDocumentId: evidence || null,
        notes: textOrNull(notes),
        observedExpiryDate: dateOrNull(observedExpiry),
      },
      { onSuccess: () => { setNotes(''); setEvidence(''); setObservedExpiry('') } },
    )
  }

  return (
    <Dialog title={`Verify: ${target.label}`} onClose={onClose} wide>
      <p className="muted">
        {target.clinicianName} &middot; {typeLabel(target.type)}
      </p>

      <h3>History</h3>
      {history.isPending ? (
        <SkeletonTable
          rows={3}
          label="Loading the check history"
          columns={[{ header: 'Checked', cell: 'mono' }, { header: 'Result', cell: 'badge' }, { header: 'Source' }, { header: 'Notes' }]}
        />
      ) : history.isError ? (
        <ErrorNotice error={history.error} onRetry={() => history.refetch()} />
      ) : history.data.items.length === 0 ? (
        <Empty>No checks recorded yet.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">Checked</th>
                <th scope="col">Result</th>
                <th scope="col">Source</th>
                <th scope="col">Notes</th>
              </tr>
            </thead>
            <tbody>
              {history.data.items.map((v) => (
                <tr key={v.verificationId}>
                  <td className="nowrap">{formatDateTime(v.checkedTimestamp)}</td>
                  <td>
                    <StatusBadge display={VERIFICATION_STATUS[v.status]} />
                  </td>
                  <td>{sourceLabel(v.source)}</td>
                  <td>{v.notes ?? '\u2014'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {canPerform && (
        <>
          {target.canTryAutomatic && (
            <section style={{ marginTop: '1.25rem' }}>
              <h3>Automatic check</h3>
              <p className="muted small">
                {target.viaNursys
                  ? 'Checks this nurse license through Nursys, which covers every state. A number it cannot find is not a failure: it goes to a person.'
                  : 'Looks for this license on the clinician\u2019s NPPES record in NpiData. A number it cannot find is not a failure: it goes to a person.'}
              </p>
              <button type="button" className="btn" disabled={automatic.isPending} onClick={() => automatic.mutate(target.credentialId)}>
                {automatic.isPending ? 'Checking\u2026' : target.viaNursys ? 'Check Nursys' : 'Try the automatic check'}
              </button>
              {automatic.data && (
                <div className={`notice ${automatic.data.requiresManual ? 'warn' : 'good'}`} role="status" style={{ marginTop: '0.75rem' }}>
                  {automatic.data.message}
                </div>
              )}
              {automatic.error ? <ErrorNotice error={automatic.error} /> : null}
            </section>
          )}

          <section style={{ marginTop: '1.25rem' }}>
            <h3>Record a manual check</h3>
            <p className="muted small">
              Check with the issuing body, then record what it said. A &ldquo;Verified&rdquo; result needs evidence: upload the screenshot or letter under Documents first.
            </p>
            <form onSubmit={submit} noValidate>
              <div className="form-grid">
                <Field label="Result" error={fieldError(record.error, 'status')}>
                  {(props) => (
                    <select {...props} value={status} onChange={(e) => setStatus(e.target.value as VerificationStatus)}>
                      {MANUAL_OUTCOMES.map((s) => (
                        <option key={s} value={s}>
                          {VERIFICATION_STATUS[s].label}
                        </option>
                      ))}
                    </select>
                  )}
                </Field>
                <Field
                  label={needsEvidence ? 'Evidence file (required)' : 'Evidence file'}
                  error={fieldError(record.error, 'evidenceDocumentId')}
                >
                  {(props) => (
                    <select {...props} value={evidence} onChange={(e) => setEvidence(e.target.value)}>
                      <option value="">{documents.isPending ? 'Loading files\u2026' : 'None'}</option>
                      {files.map((f) => (
                        <option key={f.credentialDocumentId} value={f.credentialDocumentId}>
                          {f.fileName}
                        </option>
                      ))}
                    </select>
                  )}
                </Field>
                <Field label="Expiry date the issuer shows" hint="Leave blank if it matches what is on file." error={fieldError(record.error, 'observedExpiryDate')}>
                  {(props) => <input {...props} type="date" value={observedExpiry} onChange={(e) => setObservedExpiry(e.target.value)} />}
                </Field>
              </div>
              <Field label="Notes" error={fieldError(record.error, 'notes')}>
                {(props) => <textarea {...props} value={notes} maxLength={2000} onChange={(e) => setNotes(e.target.value)} />}
              </Field>
              {record.error ? <ErrorNotice error={record.error} /> : null}
              {record.isSuccess && (
                <div className="notice good" role="status">
                  Recorded.
                </div>
              )}
              <div className="dialog-actions">
                <button type="button" className="btn" onClick={onClose}>
                  Close
                </button>
                <button type="submit" className="btn primary" disabled={record.isPending || (needsEvidence && !evidence)}>
                  {record.isPending ? 'Saving\u2026' : 'Record result'}
                </button>
              </div>
            </form>
          </section>
        </>
      )}

      {!canPerform && (
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose}>
            Close
          </button>
        </div>
      )}
    </Dialog>
  )
}
