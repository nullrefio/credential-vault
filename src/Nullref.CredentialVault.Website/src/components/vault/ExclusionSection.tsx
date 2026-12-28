import { useState, type FormEvent } from 'react'
import { StatusBadge } from '../StatusBadge'
import { Dialog, Empty, ErrorNotice, Field, fieldError } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { formatDateTime, textOrNull } from '../../lib/format'
import { useDocuments, useExclusionChecks, useRecordManualExclusion, useRunExclusionCheck } from '../../lib/queries'
import { EXCLUSION_OUTCOME, sourceLabel } from '../../lib/status'
import type { ExclusionOutcome } from '../../lib/types'

const LISTS = ['OIG LEIE', 'SAM.gov']

export function ExclusionSection({
  clinicianId,
  hasNpi,
  canRun,
  canRecord,
}: {
  clinicianId: string
  hasNpi: boolean
  canRun: boolean
  canRecord: boolean
}) {
  const checks = useExclusionChecks(clinicianId)
  const run = useRunExclusionCheck()
  const [recording, setRecording] = useState(false)

  return (
    <section aria-labelledby="exclusion-heading">
      <div className="row between">
        <h2 id="exclusion-heading">Exclusion checks</h2>
        <div className="row">
          {canRecord && (
            <button type="button" className="btn" onClick={() => setRecording(true)}>
              Record a manual result
            </button>
          )}
          {canRun && (
            <button type="button" className="btn primary" disabled={run.isPending || !hasNpi} onClick={() => run.mutate(clinicianId)}>
              {run.isPending ? 'Checking\u2026' : 'Run exclusion check'}
            </button>
          )}
        </div>
      </div>
      {!hasNpi && <p className="muted small">No NPI on file, so the lists cannot be searched automatically. Search them by name and record the result.</p>}
      {run.data?.unavailable && (
        <div className="notice warn" role="status">
          The exclusion data service could not be reached, so these results need a manual review.
        </div>
      )}
      {run.data?.anyListed && (
        <div className="notice error" role="alert">
          This clinician is listed on at least one exclusion list.
        </div>
      )}
      {run.error ? <ErrorNotice error={run.error} /> : null}

      {checks.isPending ? (
        <SkeletonTable
          rows={4}
          label="Loading exclusion checks"
          columns={[{ header: 'List' }, { header: 'Result', cell: 'badge' }, { header: 'Source' }, { header: 'Checked', cell: 'mono' }, { header: 'Detail' }]}
        />
      ) : checks.isError ? (
        <ErrorNotice error={checks.error} onRetry={() => checks.refetch()} />
      ) : checks.data.items.length === 0 ? (
        <Empty>No exclusion check has run yet.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">List</th>
                <th scope="col">Result</th>
                <th scope="col">Source</th>
                <th scope="col">Checked</th>
                <th scope="col">Detail</th>
              </tr>
            </thead>
            <tbody>
              {checks.data.items.map((c) => (
                <tr key={c.exclusionCheckId}>
                  <td>{c.listName}</td>
                  <td>
                    <StatusBadge display={EXCLUSION_OUTCOME[c.outcome]} />
                  </td>
                  <td>{sourceLabel(c.source)}</td>
                  <td className="nowrap">{formatDateTime(c.checkedTimestamp)}</td>
                  <td>{c.detail ?? '\u2014'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {recording && <ManualExclusionDialog clinicianId={clinicianId} onClose={() => setRecording(false)} />}
    </section>
  )
}

function ManualExclusionDialog({ clinicianId, onClose }: { clinicianId: string; onClose: () => void }) {
  const record = useRecordManualExclusion()
  const documents = useDocuments(clinicianId)
  const [listName, setListName] = useState(LISTS[0])
  const [outcome, setOutcome] = useState<ExclusionOutcome>('Clear')
  const [evidence, setEvidence] = useState('')
  const [detail, setDetail] = useState('')

  function submit(event: FormEvent) {
    event.preventDefault()
    record.mutate({ clinicianId, listName, outcome, evidenceDocumentId: evidence, detail: textOrNull(detail) }, { onSuccess: onClose })
  }

  return (
    <Dialog title="Record a manual exclusion result" onClose={onClose}>
      <p className="muted small">Search the list yourself, save a screenshot of the result under Documents, then record it here with that file as evidence.</p>
      <form onSubmit={submit} noValidate>
        <Field label="List" error={fieldError(record.error, 'listName')}>
          {(props) => (
            <select {...props} value={listName} onChange={(e) => setListName(e.target.value)}>
              {LISTS.map((l) => (
                <option key={l}>{l}</option>
              ))}
            </select>
          )}
        </Field>
        <Field label="Result" error={fieldError(record.error, 'outcome')}>
          {(props) => (
            <select {...props} value={outcome} onChange={(e) => setOutcome(e.target.value as ExclusionOutcome)}>
              <option value="Clear">Clear (not listed)</option>
              <option value="Listed">Listed</option>
            </select>
          )}
        </Field>
        <Field label="Evidence file (required)" error={fieldError(record.error, 'evidenceDocumentId')}>
          {(props) => (
            <select {...props} value={evidence} onChange={(e) => setEvidence(e.target.value)} required>
              <option value="">{documents.isPending ? 'Loading files\u2026' : 'Choose a file\u2026'}</option>
              {(documents.data?.items ?? []).map((f) => (
                <option key={f.credentialDocumentId} value={f.credentialDocumentId}>
                  {f.fileName}
                </option>
              ))}
            </select>
          )}
        </Field>
        <Field label="Detail" error={fieldError(record.error, 'detail')}>
          {(props) => <textarea {...props} value={detail} maxLength={1000} onChange={(e) => setDetail(e.target.value)} />}
        </Field>
        {record.error ? <ErrorNotice error={record.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={record.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={record.isPending || !evidence}>
            {record.isPending ? 'Saving\u2026' : 'Record result'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
