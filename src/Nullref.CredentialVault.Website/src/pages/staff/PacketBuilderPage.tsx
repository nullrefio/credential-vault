import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { CredentialStatusBadge } from '../../components/StatusBadge'
import { PacketsSection } from '../../components/vault/PacketsSection'
import { Empty, ErrorNotice, Field, PageHead, Pager, fieldError, useSubmitOnce } from '../../components/ui'
import { Skeleton, SkeletonField, SkeletonFieldset, SkeletonList, SkeletonRegion } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { formatDate, fullName, textOrNull, typeLabel } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useClinician, useClinicians, useCreatePacket, useCredentials } from '../../lib/queries'
import { SHAREABLE } from '../../lib/status'
import type { CreatedPacket } from '../../lib/types'

export default function PacketBuilderPage() {
  const me = useMe()
  const [params, setParams] = useSearchParams()
  const clinicianId = params.get('clinician') ?? ''
  const [search, setSearch] = useState('')
  const [pickerPage, setPickerPage] = useState(1)
  const picker = useClinicians({ search: search || undefined, pageNumber: pickerPage, pageSize: 8, order: 'lastName,asc' })

  return (
    <>
      <PageHead title="Packets" subtitle="Share verified credentials with a hospital through a private link." />
      {!clinicianId ? (
        <section aria-labelledby="pick-heading">
          <h2 id="pick-heading">Choose a clinician</h2>
          <label>
            <span className="visually-hidden">Search clinicians</span>
            <input type="search" placeholder="Name, NPI or email" value={search} onChange={(e) => {
              setSearch(e.target.value)
              setPickerPage(1)
            }}
          />
          </label>
          {picker.isPending || picker.isPlaceholderData ? (
            <SkeletonList rows={6} label="Loading clinicians" />
          ) : picker.isError ? (
            <ErrorNotice error={picker.error} onRetry={() => picker.refetch()} />
          ) : picker.data.items.length === 0 ? (
            <Empty>No clinicians match.</Empty>
          ) : (
            <ul className="plain-list">
              {picker.data.items.map((c) => (
                <li key={c.clinicianId}>
                  <button type="button" className="link-button" onClick={() => setParams({ clinician: c.clinicianId })}>
                    {fullName(c.firstName, c.lastName) || c.email}
                  </button>{' '}
                  <span className="muted small">{c.profession ?? ''} {c.npi ? `\u00b7 NPI ${c.npi}` : ''}</span>
                </li>
              ))}
            </ul>
          )}
          {picker.data && <Pager page={pickerPage} totalPages={picker.data.totalPages} onPage={setPickerPage} />}
        </section>
      ) : (
        <Builder clinicianId={clinicianId} canCreate={can(me, 'PacketCreate')} canRevoke={can(me, 'PacketRevoke')} onChange={() => setParams({})} />
      )}
    </>
  )
}

function Builder({ clinicianId, canCreate, canRevoke, onChange }: { clinicianId: string; canCreate: boolean; canRevoke: boolean; onChange: () => void }) {
  const clinician = useClinician(clinicianId)
  const credentials = useCredentials({ clinicianFilter: clinicianId, statusFilter: [...SHAREABLE], pageSize: 100, order: 'type,asc' })
  const create = useCreatePacket()
  const once = useSubmitOnce()
  const [chosen, setChosen] = useState<string[]>([])
  const [title, setTitle] = useState('')
  const [note, setNote] = useState('')
  const [days, setDays] = useState(14)
  const [evidence, setEvidence] = useState(false)
  const [created, setCreated] = useState<CreatedPacket | null>(null)
  const [copied, setCopied] = useState(false)

  if (clinician.isPending) {
    return (
      <SkeletonRegion label="Loading the packet builder">
        <div className="row" style={{ marginBottom: '1rem' }}>
          <Skeleton inline w="10rem" />
          <Skeleton inline small w="8rem" />
        </div>
        <section>
          <h2>Build a packet</h2>
          <SkeletonFieldset legend="Credentials to include" rows={3} />
        </section>
      </SkeletonRegion>
    )
  }
  if (clinician.isError) return <ErrorNotice error={clinician.error} onRetry={() => clinician.refetch()} />
  const name = fullName(clinician.data.firstName, clinician.data.lastName)

  function toggle(id: string) {
    setChosen((current) => (current.includes(id) ? current.filter((x) => x !== id) : [...current, id]))
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    once((done) =>
      create.mutate(
        {
          clinicianId,
        title: title.trim(),
        recipientNote: textOrNull(note),
        credentialIds: chosen,
        expiresInDays: days,
        includeEvidence: evidence,
      },
        {
          onSuccess: (result) => {
            setCreated(result)
            setChosen([])
            setTitle('')
            setNote('')
            setEvidence(false)
          },
          onSettled: done,
        },
      ),
    )
  }

  const link = created ? `${window.location.origin}/p/${created.token}` : ''

  return (
    <>
      <p className="row">
        <strong>{name}</strong>
        <button type="button" className="link-button" onClick={onChange}>
          Choose someone else
        </button>
        <Link to={`/staff/clinicians/${clinicianId}`}>Open record</Link>
      </p>

      {created && (
        <div className="notice good" role="status">
          <p>
            <strong>Packet created.</strong> Copy the link now. For safety it is shown once and cannot be recovered; if it is lost, revoke the packet and build another.
          </p>
          <div className="row">
            <input type="text" readOnly value={link} aria-label="Packet link" onFocus={(e) => e.currentTarget.select()} style={{ flex: 1 }} />
            <button
              type="button"
              className="btn"
              onClick={() => {
                navigator.clipboard.writeText(link).then(() => setCopied(true)).catch(() => setCopied(false))
              }}
            >
              {copied ? 'Copied' : 'Copy link'}
            </button>
          </div>
        </div>
      )}

      {canCreate && (
        <section aria-labelledby="build-heading">
          <h2 id="build-heading">Build a packet</h2>
          <p className="muted small">Only verified credentials, and ones expiring soon, can be shared. The hospital sees live status, not a copy.</p>
          {credentials.isPending || credentials.isPlaceholderData ? (
            <SkeletonRegion label="Loading the clinician's credentials">
              <SkeletonFieldset legend="Credentials to include" rows={3} />
              <div className="form-grid">
                <SkeletonField label="3rem" />
                <SkeletonField label="9rem" />
              </div>
              <SkeletonField label="8rem" />
            </SkeletonRegion>
          ) : credentials.isError ? (
            <ErrorNotice error={credentials.error} onRetry={() => credentials.refetch()} />
          ) : credentials.data.items.length === 0 ? (
            <Empty>Nothing is verified yet, so there is nothing to share.</Empty>
          ) : (
            <form onSubmit={submit} noValidate>
              <fieldset>
                <legend>Credentials to include</legend>
                {credentials.data.items.map((c) => (
                  <label key={c.credentialId} className="row">
                    <input type="checkbox" checked={chosen.includes(c.credentialId)} onChange={() => toggle(c.credentialId)} />
                    <span>
                      {typeLabel(c.type)}
                      {c.issuingState ? ` (${c.issuingState})` : ''} {c.number ?? ''} &middot; expires {formatDate(c.expiryDate)}
                    </span>
                    <CredentialStatusBadge status={c.status} />
                  </label>
                ))}
              </fieldset>
              <div className="form-grid">
                <Field label="Title" error={fieldError(create.error, 'title')}>
                  {(props) => <input {...props} type="text" maxLength={200} value={title} onChange={(e) => setTitle(e.target.value)} required />}
                </Field>
                <Field label="Link stays open for" error={fieldError(create.error, 'expiresInDays')}>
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
              </div>
              <Field label="Who is it for?" hint="Shown to the recipient, e.g. the hospital's credentialing office." error={fieldError(create.error, 'recipientNote')}>
                {(props) => <input {...props} type="text" maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} />}
              </Field>
              <label className="row">
                <input type="checkbox" checked={evidence} onChange={(e) => setEvidence(e.target.checked)} />
                <span>
                  Let the hospital download the evidence files attached to these credentials
                  <span className="muted small"> &middot; scans and documents, not just status. Each download is logged.</span>
                </span>
              </label>
              {create.error ? <ErrorNotice error={create.error} /> : null}
              <button type="submit" className="btn primary form-submit" disabled={create.isPending || chosen.length === 0 || !title.trim()}>
                {create.isPending ? 'Creating\u2026' : 'Create packet link'}
              </button>
            </form>
          )}
        </section>
      )}

      <PacketsSection clinicianId={clinicianId} canRevoke={canRevoke} canCreate={false} />
    </>
  )
}
