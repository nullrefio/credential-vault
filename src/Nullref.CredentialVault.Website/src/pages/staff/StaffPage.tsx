import { useState, type FormEvent } from 'react'
import { StatusBadge } from '../../components/StatusBadge'
import { ConfirmDialog, Dialog, Empty, ErrorNotice, Field, PageHead, fieldError } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { formatDateTime } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useCreateStaff, useStaff, useStaffSetupLink, useUpdateStaff } from '../../lib/queries'
import type { StaffRole, StaffSetupLink, StaffUser } from '../../lib/types'

const ROLES: { value: StaffRole; label: string; hint: string }[] = [
  { value: 'Admin', label: 'Admin', hint: 'Full control, including staff seats' },
  { value: 'Credentialer', label: 'Credentialer', hint: 'Verifies credentials and builds packets' },
  { value: 'Recruiter', label: 'Recruiter', hint: 'Manages clinicians and requests references' },
  { value: 'Executive', label: 'Executive', hint: 'Insights and rates, read-only' },
  { value: 'Viewer', label: 'Viewer', hint: 'Read-only' },
]

const hintFor = (role: StaffRole) => ROLES.find((r) => r.value === role)?.hint ?? ''

/** The address a person opens to choose their password. The token is the secret; the email is the second check. */
const setupUrl = (link: StaffSetupLink) =>
  `${window.location.origin}/reset-password?token=${encodeURIComponent(link.token)}&email=${encodeURIComponent(link.staffUser.email)}`

/**
 * Staff seats, admins only. Nobody sets anyone else's password: a new seat comes with a one-time link, shown once like a
 * packet link, and the person chooses their own password on the reset page.
 */
export default function StaffPage() {
  const me = useMe()
  const staff = useStaff()
  const canEdit = can(me, 'StaffEdit')
  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState<StaffUser | null>(null)
  const [link, setLink] = useState<StaffSetupLink | null>(null)
  const issue = useStaffSetupLink()

  return (
    <>
      <PageHead
        title="Staff"
        subtitle="Who can sign in to Credential Vault, and what each seat may do."
        actions={
          canEdit && (
            <button type="button" className="btn primary" onClick={() => setAdding(true)}>
              Add a seat
            </button>
          )
        }
      />

      {staff.isPending ? (
        <SkeletonTable
          rows={5}
          label="Loading staff seats"
          columns={[
            { header: 'Name', cell: 'two-line' },
            { header: 'Role', cell: 'two-line' },
            { header: 'Seat', cell: 'badge' },
            { header: 'Last signed in', cell: 'mono' },
            { header: '', cell: 'actions-2' },
          ]}
        />
      ) : staff.isError ? (
        <ErrorNotice error={staff.error} onRetry={() => staff.refetch()} />
      ) : staff.data.items.length === 0 ? (
        <Empty>No staff seats yet.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="visually-hidden">Staff seats</caption>
            <thead>
              <tr>
                <th scope="col">Name</th>
                <th scope="col">Role</th>
                <th scope="col">Seat</th>
                <th scope="col">Last signed in</th>
                <th scope="col">
                  <span className="visually-hidden">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {staff.data.items.map((s) => (
                <tr key={s.staffUserId}>
                  <td>
                    {s.displayName}
                    {s.isCurrentUser && <span className="muted small"> (you)</span>}
                    <div className="muted small">{s.email}</div>
                  </td>
                  <td>
                    {s.role}
                    <div className="muted small">{hintFor(s.role)}</div>
                  </td>
                  <td>
                    <StatusBadge
                      display={s.isActive ? { label: 'Active', tone: 'good', glyph: '✓' } : { label: 'Deactivated', tone: 'neutral', glyph: '○' }}
                    />
                  </td>
                  <td className="nowrap">{s.lastLoginTimestamp ? formatDateTime(s.lastLoginTimestamp) : 'Never'}</td>
                  <td className="actions">
                    {canEdit && (
                      <div className="row" style={{ justifyContent: 'flex-end', flexWrap: 'nowrap' }}>
                        <button type="button" className="btn small" onClick={() => setEditing(s)}>
                          Edit
                        </button>
                        {s.isActive && (
                          <button
                            type="button"
                            className="btn small"
                            disabled={issue.isPending}
                            onClick={() => issue.mutate(s.staffUserId, { onSuccess: setLink })}
                          >
                            New setup link
                          </button>
                        )}
                      </div>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {issue.isError && <ErrorNotice error={issue.error} />}

      {adding && (
        <AddDialog
          onClose={() => setAdding(false)}
          onCreated={(created) => {
            setAdding(false)
            setLink(created)
          }}
        />
      )}
      {editing && <EditDialog seat={editing} onClose={() => setEditing(null)} />}
      {link && <LinkDialog link={link} onClose={() => setLink(null)} />}
    </>
  )
}

function RoleSelect({ value, onChange, disabled, id }: { value: StaffRole; onChange: (role: StaffRole) => void; disabled?: boolean; id?: string }) {
  return (
    <select id={id} value={value} disabled={disabled} onChange={(e) => onChange(e.target.value as StaffRole)}>
      {ROLES.map((r) => (
        <option key={r.value} value={r.value}>
          {r.label}
        </option>
      ))}
    </select>
  )
}

function AddDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (link: StaffSetupLink) => void }) {
  const create = useCreateStaff()
  const [email, setEmail] = useState('')
  const [name, setName] = useState('')
  const [role, setRole] = useState<StaffRole>('Viewer')

  function submit(event: FormEvent) {
    event.preventDefault()
    create.mutate({ email: email.trim(), displayName: name.trim(), role }, { onSuccess: onCreated })
  }

  return (
    <Dialog title="Add a staff seat" onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <Field label="Name" error={fieldError(create.error, 'displayName')}>
          {(props) => <input {...props} type="text" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} required />}
        </Field>
        <Field label="Email" error={fieldError(create.error, 'email')}>
          {(props) => <input {...props} type="email" autoComplete="off" maxLength={254} value={email} onChange={(e) => setEmail(e.target.value)} required />}
        </Field>
        <Field label="Role" hint={hintFor(role)} error={fieldError(create.error, 'role')}>
          {(props) => <RoleSelect id={props.id} value={role} onChange={setRole} />}
        </Field>
        {create.error ? <ErrorNotice error={create.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={create.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={create.isPending || !email.trim() || !name.trim()}>
            {create.isPending ? 'Adding…' : 'Add seat'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}

function EditDialog({ seat, onClose }: { seat: StaffUser; onClose: () => void }) {
  const update = useUpdateStaff()
  const [name, setName] = useState(seat.displayName)
  const [role, setRole] = useState<StaffRole>(seat.role)
  const [active, setActive] = useState(seat.isActive)
  const [confirming, setConfirming] = useState(false)

  function save() {
    update.mutate({ staffUserId: seat.staffUserId, displayName: name.trim(), role, isActive: active }, { onSuccess: onClose })
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    // Switching a seat off signs the person out on their next request, so say so before doing it.
    if (seat.isActive && !active) setConfirming(true)
    else save()
  }

  if (confirming) {
    return (
      <ConfirmDialog
        title={`Deactivate ${seat.displayName}?`}
        consequence={`${seat.displayName} will be signed out on their next request and cannot sign in until the seat is switched back on.`}
        confirmLabel="Deactivate seat"
        busy={update.isPending}
        error={update.error}
        onConfirm={save}
        onClose={() => setConfirming(false)}
      />
    )
  }

  return (
    <Dialog title={`Edit ${seat.displayName}`} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <Field label="Name" error={fieldError(update.error, 'displayName')}>
          {(props) => <input {...props} type="text" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} required />}
        </Field>
        <Field
          label="Role"
          hint={seat.isCurrentUser ? 'You cannot change your own role. Ask another admin.' : hintFor(role)}
          error={fieldError(update.error, 'role')}
        >
          {(props) => <RoleSelect id={props.id} value={role} onChange={setRole} disabled={seat.isCurrentUser} />}
        </Field>
        <label className="row">
          <input type="checkbox" checked={active} disabled={seat.isCurrentUser} onChange={(e) => setActive(e.target.checked)} />
          <span>
            Seat is active
            <span className="muted small"> &middot; a deactivated seat is signed out on its next request and cannot sign in</span>
          </span>
        </label>
        {update.error ? <ErrorNotice error={update.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={update.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={update.isPending || !name.trim()}>
            {update.isPending ? 'Saving…' : 'Save changes'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}

function LinkDialog({ link, onClose }: { link: StaffSetupLink; onClose: () => void }) {
  const [copied, setCopied] = useState(false)
  const url = setupUrl(link)

  return (
    <Dialog title={`Setup link for ${link.staffUser.displayName}`} onClose={onClose}>
      <p>
        Send this link to {link.staffUser.email}. They open it to choose their own password. It works once, expires on{' '}
        {formatDateTime(link.expiresTimestamp)}, and cannot be shown again; if it is lost, issue a new one.
      </p>
      <div className="row">
        <input type="text" readOnly value={url} aria-label="Setup link" onFocus={(e) => e.currentTarget.select()} style={{ flex: 1 }} />
        <button
          type="button"
          className="btn"
          onClick={() => {
            navigator.clipboard.writeText(url).then(() => setCopied(true)).catch(() => setCopied(false))
          }}
        >
          {copied ? 'Copied' : 'Copy link'}
        </button>
      </div>
      <div className="dialog-actions">
        <button type="button" className="btn primary" onClick={onClose}>
          Done
        </button>
      </div>
    </Dialog>
  )
}
