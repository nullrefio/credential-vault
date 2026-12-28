import { useState, type FormEvent } from 'react'
import { Dialog, Empty, ErrorNotice, Field, fieldError, PageHead, useSubmitOnce } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { HEALTH_GROUPS } from '../../lib/status'
import { typeLabel } from '../../lib/format'
import { useHealthItemTypes, useSaveHealthItemType } from '../../lib/queries'
import type { CredentialType, HealthItemType, HealthValidityKind } from '../../lib/types'

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']

const KINDS: { value: HealthValidityKind; label: string }[] = [
  { value: 'Months', label: 'Months' },
  { value: 'Days', label: 'Days' },
  { value: 'SeasonEnd', label: 'Until a season ends' },
  { value: 'None', label: 'Does not expire' },
]

/** How long an item stays valid, in words. */
function validityText(t: Pick<HealthItemType, 'validityKind' | 'validityAmount' | 'seasonEndMonth' | 'seasonEndDay'>): string {
  switch (t.validityKind) {
    case 'Months':
      return `${t.validityAmount} month${t.validityAmount === 1 ? '' : 's'}`
    case 'Days':
      return `${t.validityAmount} day${t.validityAmount === 1 ? '' : 's'}`
    case 'SeasonEnd':
      return `Until ${t.seasonEndDay} ${MONTHS[(t.seasonEndMonth ?? 1) - 1]}`
    case 'None':
      return 'Does not expire'
    default:
      return '—'
  }
}

/** Admin: the health and screening item types and how long each stays valid. Staff do not type an expiry; the rule works it out from the result date. */
export default function HealthItemTypesPage() {
  const types = useHealthItemTypes()
  const [editing, setEditing] = useState<HealthItemType | 'new' | null>(null)

  return (
    <>
      <PageHead
        title="Health item types"
        subtitle="The immunizations, tests and screenings the agency tracks and how long each is valid. A record's expiry is worked out from this when its result date is entered."
        actions={
          <button type="button" className="btn primary" onClick={() => setEditing('new')}>
            Add an item type
          </button>
        }
      />
      {types.isPending ? (
        <SkeletonTable rows={8} label="Loading item types" columns={[{ header: 'Item' }, { header: 'Kind' }, { header: 'Valid for' }, { header: 'Declination' }, { header: '', cell: 'actions' }]} />
      ) : types.isError ? (
        <ErrorNotice error={types.error} onRetry={() => types.refetch()} />
      ) : types.data.items.length === 0 ? (
        <Empty>No item types.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">Item</th>
                <th scope="col">Kind</th>
                <th scope="col">Valid for</th>
                <th scope="col">Declination</th>
                <th scope="col">
                  <span className="visually-hidden">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {types.data.items.map((t) => (
                <tr key={t.healthItemTypeId}>
                  <td>
                    {t.subType}
                    {!t.isActive && <div className="muted small">Switched off</div>}
                  </td>
                  <td>{typeLabel(t.credentialType)}</td>
                  <td>{validityText(t)}</td>
                  <td>{t.allowsDeclination ? 'Can be declined' : '—'}</td>
                  <td className="actions">
                    <button type="button" className="btn small" onClick={() => setEditing(t)}>
                      Edit
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {editing && <TypeDialog type={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function TypeDialog({ type, onClose }: { type?: HealthItemType; onClose: () => void }) {
  const once = useSubmitOnce()
  const save = useSaveHealthItemType()
  const [credentialType, setCredentialType] = useState<CredentialType>(type?.credentialType ?? 'Immunization')
  const [subType, setSubType] = useState(type?.subType ?? '')
  const [kind, setKind] = useState<HealthValidityKind>(type?.validityKind ?? 'Months')
  const [amount, setAmount] = useState(String(type?.validityAmount ?? 12))
  const [month, setMonth] = useState(String(type?.seasonEndMonth ?? 3))
  const [day, setDay] = useState(String(type?.seasonEndDay ?? 31))
  const [allowsDeclination, setAllowsDeclination] = useState(type?.allowsDeclination ?? false)
  const [isActive, setIsActive] = useState(type?.isActive ?? true)

  function submit(event: FormEvent) {
    event.preventDefault()
    once((done) =>
      save.mutate(
        {
          healthItemTypeId: type?.healthItemTypeId ?? null,
          credentialType,
          subType: subType.trim(),
          validityKind: kind,
          validityAmount: kind === 'Months' || kind === 'Days' ? Number(amount) || null : null,
          seasonEndMonth: kind === 'SeasonEnd' ? Number(month) : null,
          seasonEndDay: kind === 'SeasonEnd' ? Number(day) : null,
          allowsDeclination: credentialType === 'Immunization' && allowsDeclination,
          isActive,
        },
        { onSuccess: onClose, onSettled: done },
      ),
    )
  }

  return (
    <Dialog title={type ? 'Edit item type' : 'Add an item type'} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <div className="form-grid">
          <Field label="Kind" error={fieldError(save.error, 'credentialType')}>
            {(props) => (
              <select {...props} value={credentialType} disabled={!!type} onChange={(e) => setCredentialType(e.target.value as CredentialType)}>
                {HEALTH_GROUPS.map((g) => (
                  <option key={g.type} value={g.type}>
                    {typeLabel(g.type)}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Name" error={fieldError(save.error, 'subType')}>
            {(props) => <input {...props} type="text" value={subType} maxLength={50} onChange={(e) => setSubType(e.target.value)} />}
          </Field>
          <Field label="Valid for" error={fieldError(save.error, 'validityKind')}>
            {(props) => (
              <select {...props} value={kind} onChange={(e) => setKind(e.target.value as HealthValidityKind)}>
                {KINDS.map((k) => (
                  <option key={k.value} value={k.value}>
                    {k.label}
                  </option>
                ))}
              </select>
            )}
          </Field>
          {(kind === 'Months' || kind === 'Days') && (
            <Field label={kind === 'Months' ? 'Number of months' : 'Number of days'} error={fieldError(save.error, 'validityAmount')}>
              {(props) => <input {...props} type="number" min={1} max={1200} value={amount} onChange={(e) => setAmount(e.target.value)} />}
            </Field>
          )}
          {kind === 'SeasonEnd' && (
            <>
              <Field label="Season ends in" error={fieldError(save.error, 'seasonEndMonth')}>
                {(props) => (
                  <select {...props} value={month} onChange={(e) => setMonth(e.target.value)}>
                    {MONTHS.map((m, i) => (
                      <option key={m} value={i + 1}>
                        {m}
                      </option>
                    ))}
                  </select>
                )}
              </Field>
              <Field label="On day" error={fieldError(save.error, 'seasonEndDay')}>
                {(props) => <input {...props} type="number" min={1} max={31} value={day} onChange={(e) => setDay(e.target.value)} />}
              </Field>
            </>
          )}
        </div>
        {credentialType === 'Immunization' && (
          <label className="row">
            <input type="checkbox" checked={allowsDeclination} onChange={(e) => setAllowsDeclination(e.target.checked)} />
            A clinician may decline this with an exemption
          </label>
        )}
        <label className="row">
          <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
          In use
        </label>
        {save.error ? <ErrorNotice error={save.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={save.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={save.isPending}>
            {save.isPending ? 'Saving…' : 'Save'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
