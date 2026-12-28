import { useState } from 'react'
import { CredentialStatusBadge } from '../StatusBadge'
import { Dialog, ErrorNotice } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { downloadClinicianFilePdf } from '../../lib/api'
import { formatDate, typeLabel } from '../../lib/format'
import { useClinicianFile } from '../../lib/queries'

const today = () => new Date().toISOString().slice(0, 10)

/** Whole days from the chosen day back to today (UTC), which is how the API takes the date. */
export const daysBack = (asOf: string, now: string = today()) => Math.max(0, Math.round((Date.parse(now) - Date.parse(asOf)) / 86_400_000))

/**
 * The clinician's file as it stood at the end of a chosen day: every credential with its status that day, the checks behind it, the
 * exclusion screening and the references. Download makes the PDF an auditor reads.
 */
export function AuditFileDialog({ clinicianId, clinicianName, startDate, onClose }: { clinicianId: string; clinicianName: string; startDate?: string; onClose: () => void }) {
  const [asOf, setAsOf] = useState(startDate ?? today())
  const [downloading, setDownloading] = useState(false)
  const [failure, setFailure] = useState<unknown>(null)
  const daysAgo = daysBack(asOf)
  const file = useClinicianFile(clinicianId, daysAgo)

  async function download() {
    setDownloading(true)
    setFailure(null)
    try {
      await downloadClinicianFilePdf(clinicianId, daysAgo, asOf, clinicianName)
    } catch (e) {
      setFailure(e)
    } finally {
      setDownloading(false)
    }
  }

  return (
    <Dialog title="Audit file" onClose={onClose} wide>
      <div className="row between">
        <label className="inline-field">
          As of
          <input type="date" value={asOf} onChange={(e) => setAsOf(e.target.value)} max={today()} />
        </label>
        <button type="button" className="btn primary" onClick={download} disabled={downloading || !asOf}>
          {downloading ? 'Preparing…' : 'Download PDF'}
        </button>
      </div>
      <p className="muted small">Every credential as it stood at the end of that day, rebuilt from the record of edits and checks.</p>
      {failure ? <ErrorNotice error={failure} /> : null}

      {file.isPending ? (
        <SkeletonTable columns={[{ header: 'Credential' }, { header: 'State' }, { header: 'Expires' }, { header: 'Status' }]} rows={3} label="Loading the file" />
      ) : file.isError ? (
        <ErrorNotice error={file.error} onRetry={() => file.refetch()} />
      ) : (
        <>
          {(file.data.credentials ?? []).length === 0 ? (
            <div className="empty">Nothing was on file on {formatDate(file.data.asOf)}.</div>
          ) : (
            <div className="table-wrap">
              <table className="data">
                <caption className="visually-hidden">Credentials on {formatDate(file.data.asOf)}</caption>
                <thead>
                  <tr>
                    <th scope="col">Credential</th>
                    <th scope="col">State</th>
                    <th scope="col">Number</th>
                    <th scope="col">Expires</th>
                    <th scope="col">Status that day</th>
                    <th scope="col">Checks</th>
                  </tr>
                </thead>
                <tbody>
                  {(file.data.credentials ?? []).map((c) => (
                    <tr key={c.credentialId}>
                      <td>
                        {typeLabel(c.type)}
                        {c.subType ? ` (${c.subType})` : ''}
                      </td>
                      <td>{c.issuingState ?? '—'}</td>
                      <td className="mono">{c.number ?? '—'}</td>
                      <td>{formatDate(c.expiryDate)}</td>
                      <td>
                        <CredentialStatusBadge status={c.status} />
                      </td>
                      <td>{c.verifications?.length ?? 0}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
          <p className="muted small">
            {file.data.exclusionChecks?.length ?? 0} exclusion checks and {file.data.references?.length ?? 0} references on record by then.
          </p>
        </>
      )}
    </Dialog>
  )
}
