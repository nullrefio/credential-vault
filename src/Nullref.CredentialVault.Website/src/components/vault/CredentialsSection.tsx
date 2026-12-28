import { useState } from 'react'
import { CredentialStatusBadge } from '../StatusBadge'
import { ConfirmDialog, Empty, ErrorNotice, Pager } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { CredentialFormDialog } from './CredentialFormDialog'
import { VerifyDialog, type VerifyTarget } from './VerifyDialog'
import { OPEN_ASSIGNMENT_STATUSES } from '../../lib/status'
import { formatDate, formatDaysUntil, fullName, typeLabel } from '../../lib/format'
import { useAssignments, useCredentials, useDeleteCredential } from '../../lib/queries'
import type { Credential } from '../../lib/types'

export interface CredentialsSectionProps {
  clinicianId: string
  clinicianName: string
  /** Has an NPI, so the automatic check can run. */
  hasNpi: boolean
  /** A nurse, so a license can be checked through Nursys even without an NPI. */
  isNurse?: boolean
  canAdd: boolean
  canEdit: boolean
  canDelete: boolean
  canVerify: boolean
  /** Show which open assignments each credential is needed for. */
  showNeededFor?: boolean
}

const PAGE_SIZE = 25

/** The credential grid for one clinician, shared by the staff detail page and the clinician's own page. */
export function CredentialsSection(props: CredentialsSectionProps) {
  const [page, setPage] = useState(1)
  const credentials = useCredentials({ clinicianFilter: props.clinicianId, pageNumber: page, pageSize: PAGE_SIZE, order: 'type,asc' })
  const remove = useDeleteCredential()
  const assignments = useAssignments(
    { clinicianId: props.clinicianId, includeChecklist: true, statusFilter: [...OPEN_ASSIGNMENT_STATUSES], pageSize: 50 },
    !!props.showNeededFor,
  )
  // credential id -> "Needed for Mercy General until Jun 2"
  const neededFor = new Map<string, string[]>()
  for (const a of assignments.data?.items ?? [])
    for (const item of a.checklist ?? [])
      if (item.credentialId && !item.isOptional)
        neededFor.set(item.credentialId, [...(neededFor.get(item.credentialId) ?? []), `Needed for ${a.facilityName} until ${formatDate(a.endDate)}`])

  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState<Credential | null>(null)
  const [verifying, setVerifying] = useState<VerifyTarget | null>(null)
  const [deleting, setDeleting] = useState<Credential | null>(null)

  const verifyTarget = (c: Credential): VerifyTarget => ({
    credentialId: c.credentialId,
    clinicianId: c.clinicianId,
    clinicianName: props.clinicianName,
    type: c.type,
    label: [typeLabel(c.type), c.issuingState, c.number].filter(Boolean).join(' '),
    canTryAutomatic: (props.hasNpi || !!props.isNurse) && c.type === 'StateLicense',
    viaNursys: !!props.isNurse,
  })

  return (
    <section aria-labelledby="credentials-heading">
      <div className="row between">
        <h2 id="credentials-heading">Credentials</h2>
        {props.canAdd && (
          <button type="button" className="btn primary small" onClick={() => setAdding(true)}>
            Add a credential
          </button>
        )}
      </div>

      {credentials.isPending || credentials.isPlaceholderData ? (
        <SkeletonTable
          rows={4}
          label="Loading credentials"
          columns={[
            { header: 'Credential' },
            { header: 'Issued by' },
            { header: 'Number', cell: 'mono' },
            { header: 'Expires', cell: 'date' },
          ]}
        />
      ) : credentials.isError ? (
        <ErrorNotice error={credentials.error} onRetry={() => credentials.refetch()} />
      ) : credentials.data.items.length === 0 ? (
        <Empty>No credentials on file yet.</Empty>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <caption className="visually-hidden">Credentials for {props.clinicianName}</caption>
              <thead>
                <tr>
                  <th scope="col">Credential</th>
                  <th scope="col">Issued by</th>
                  <th scope="col">Number</th>
                  <th scope="col">Expires</th>
                </tr>
              </thead>
              {credentials.data.items.map((c) => (
                <tbody key={c.credentialId} className="grouped">
                  <tr>
                    <td>
                      {typeLabel(c.type)}
                      {c.subType ? ` ${c.subType}` : ''}
                      {c.issuingState ? ` (${c.issuingState})` : ''}
                      {(neededFor.get(c.credentialId) ?? []).map((text) => (
                        <div key={text} className="muted small">
                          {text}
                        </div>
                      ))}
                    </td>
                    <td>
                      {c.issuingBody ?? '\u2014'}
                      {c.isMultistate && <div className="muted small">Multistate (compact){c.compactJurisdiction ? ` \u00b7 ${c.compactJurisdiction}` : ''}</div>}
                    </td>
                    <td className="mono">{c.number ?? '\u2014'}</td>
                    <td className="nowrap">
                      {formatDate(c.expiryDate)}
                      {c.expiryDate && <div className="muted small">{formatDaysUntil(c.daysUntilExpiry)}</div>}
                    </td>
                  </tr>
                  <tr className="sub">
                    <td colSpan={4}>
                      <div className="cell-actions">
                        <div className="row">
                          <CredentialStatusBadge status={c.status} />
                          {c.status === 'Verified' && c.latestCheckSource === 'Nursys' && <span className="muted small">Checked through Nursys</span>}
                        </div>
                        <div className="row">
                          <button type="button" className="btn tiny" onClick={() => setVerifying(verifyTarget(c))}>
                            {props.canVerify ? 'Verify' : 'History'}
                          </button>
                          {props.canEdit && (
                            <button type="button" className="btn tiny" onClick={() => setEditing(c)}>
                              Edit
                            </button>
                          )}
                          {props.canDelete && (
                            <button type="button" className="btn tiny danger" onClick={() => setDeleting(c)}>
                              Remove
                            </button>
                          )}
                        </div>
                      </div>
                    </td>
                  </tr>
                </tbody>
              ))}
            </table>
          </div>
          <Pager page={page} totalPages={credentials.data.totalPages} onPage={setPage} />
        </>
      )}

      {adding && <CredentialFormDialog clinicianId={props.clinicianId} onClose={() => setAdding(false)} />}
      {editing && <CredentialFormDialog clinicianId={props.clinicianId} credential={editing} onClose={() => setEditing(null)} />}
      {verifying && <VerifyDialog target={verifying} canPerform={props.canVerify} onClose={() => setVerifying(null)} />}
      {deleting && (
        <ConfirmDialog
          title="Remove this credential?"
          consequence={
            <>
              {fullName(null, props.clinicianName)} will no longer have this {typeLabel(deleting.type).toLowerCase()} on file. It
              disappears from the grid and from any new packet. Packets already shared stop showing it. This cannot be undone from here.
            </>
          }
          confirmLabel="Remove credential"
          busy={remove.isPending}
          error={remove.error}
          onClose={() => { remove.reset(); setDeleting(null) }}
          onConfirm={() => remove.mutate(deleting.credentialId, { onSuccess: () => setDeleting(null) })}
        />
      )}
    </section>
  )
}
