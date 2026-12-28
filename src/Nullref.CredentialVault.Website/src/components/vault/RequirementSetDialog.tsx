import { useState, type FormEvent } from 'react'
import { Dialog, ErrorNotice, Field, fieldError, useSubmitOnce } from '../ui'
import { textOrNull, typeLabel } from '../../lib/format'
import { useCreateRequirementSet, useRequirementSets, useUpdateRequirementSet } from '../../lib/queries'
import { CREDENTIAL_TYPES, SUB_TYPE_SUGGESTIONS } from '../../lib/status'
import type { CredentialType, RequirementItemInput, RequirementSet } from '../../lib/types'

const blank = (): RequirementItemInput => ({
  credentialType: 'StateLicense',
  subType: null,
  mustBeVerified: true,
  mustBeValidThroughAssignmentEnd: true,
  acceptsCompactLicense: false,
  acceptsDeclination: false,
  isOptional: false,
  notes: null,
})

const toInput = (s: RequirementSet): RequirementItemInput[] =>
  (s.items ?? []).map((i) => ({
    requirementItemId: i.requirementItemId,
    credentialType: i.credentialType,
    subType: i.subType ?? null,
    mustBeVerified: i.mustBeVerified,
    mustBeValidThroughAssignmentEnd: i.mustBeValidThroughAssignmentEnd,
    acceptsCompactLicense: i.acceptsCompactLicense,
    acceptsDeclination: i.acceptsDeclination,
    isOptional: i.isOptional,
    notes: i.notes ?? null,
  }))

/**
 * Create a facility's requirement set (blank, or copied from the library) or edit one. The lines are edited as a list
 * and saved together; a line that is removed here also drops its gaps, so readiness is recomputed on save.
 */
export function RequirementSetDialog({ facilityId, set, onClose }: { facilityId: string; set?: RequirementSet; onClose: () => void }) {
  const once = useSubmitOnce()
  const create = useCreateRequirementSet()
  const update = useUpdateRequirementSet()
  const editing = set !== undefined
  const mutation = editing ? update : create
  const library = useRequirementSets({ libraryFilter: true, isActiveFilter: true, pageSize: 100 }, !editing)

  const [name, setName] = useState(set?.name ?? '')
  const [profession, setProfession] = useState(set?.profession ?? '')
  const [unit, setUnit] = useState(set?.unit ?? '')
  const [isActive, setIsActive] = useState(set?.isActive ?? true)
  const [items, setItems] = useState<RequirementItemInput[]>(set ? toInput(set) : [])
  const [copyFrom, setCopyFrom] = useState('')

  const patch = (index: number, change: Partial<RequirementItemInput>) =>
    setItems((current) => current.map((item, i) => (i === index ? { ...item, ...change } : item)))
  const move = (index: number, by: -1 | 1) =>
    setItems((current) => {
      const next = [...current]
      const target = index + by
      if (target < 0 || target >= next.length) return current
      ;[next[index], next[target]] = [next[target], next[index]]
      return next
    })

  function pickLibrary(id: string) {
    setCopyFrom(id)
    const chosen = library.data?.items.find((s) => s.requirementSetId === id)
    if (chosen) {
      setItems(toInput(chosen).map((i) => ({ ...i, requirementItemId: null })))
      if (!name.trim()) setName(chosen.name)
    } else {
      setItems([])
    }
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    const common = { name: name.trim(), profession: textOrNull(profession), unit: textOrNull(unit), items }
    if (set) {
      once((done) => update.mutate({ requirementSetId: set.requirementSetId, isActive, ...common }, { onSuccess: onClose, onSettled: done }))
    } else {
      once((done) =>
        create.mutate({ facilityId, copyFromRequirementSetId: copyFrom || null, ...common }, { onSuccess: onClose, onSettled: done }),
    )
    }
  }

  return (
    <Dialog title={editing ? 'Edit requirement set' : 'New requirement set'} onClose={onClose} wide>
      <form onSubmit={submit} noValidate>
        {!editing && (
          <Field label="Start from" hint="Copy a library set, then change the lines for this facility.">
            {(props) => (
              <select {...props} value={copyFrom} onChange={(e) => pickLibrary(e.target.value)}>
                <option value="">A blank set</option>
                {(library.data?.items ?? []).map((s) => (
                  <option key={s.requirementSetId} value={s.requirementSetId}>
                    {s.name}
                  </option>
                ))}
              </select>
            )}
          </Field>
        )}
        <div className="form-grid">
          <Field label="Name" error={fieldError(mutation.error, 'name')}>
            {(props) => <input {...props} type="text" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} />}
          </Field>
          <Field label="Profession" error={fieldError(mutation.error, 'profession')}>
            {(props) => <input {...props} type="text" maxLength={100} value={profession} onChange={(e) => setProfession(e.target.value)} />}
          </Field>
          <Field label="Unit" error={fieldError(mutation.error, 'unit')}>
            {(props) => <input {...props} type="text" maxLength={100} value={unit} onChange={(e) => setUnit(e.target.value)} />}
          </Field>
          {editing && (
            <label className="row">
              <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              In use
            </label>
          )}
        </div>

        <fieldset>
          <legend>Requirements</legend>
          {items.length === 0 && <p className="muted small">No lines yet. Add what the facility asks for.</p>}
          <ol className="plain-list">
            {items.map((item, index) => {
              const n = index + 1
              return (
                <li key={item.requirementItemId ?? `new-${index}`} className="card">
                  <div className="form-grid">
                    <label className="field">
                      <span>Type (line {n})</span>
                      <select value={item.credentialType} onChange={(e) => patch(index, { credentialType: e.target.value as CredentialType })}>
                        {CREDENTIAL_TYPES.map((t) => (
                          <option key={t} value={t}>
                            {typeLabel(t)}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label className="field">
                      <span>Sub-type (line {n})</span>
                      <input
                        type="text"
                        list="requirement-sub-types"
                        maxLength={50}
                        value={item.subType ?? ''}
                        onChange={(e) => patch(index, { subType: textOrNull(e.target.value) })}
                      />
                    </label>
                  </div>
                  <div className="row">
                    <label className="row">
                      <input type="checkbox" checked={item.mustBeVerified} onChange={(e) => patch(index, { mustBeVerified: e.target.checked })} />
                      Must be verified
                    </label>
                    <label className="row">
                      <input
                        type="checkbox"
                        checked={item.mustBeValidThroughAssignmentEnd}
                        onChange={(e) => patch(index, { mustBeValidThroughAssignmentEnd: e.target.checked })}
                      />
                      Valid through the end
                    </label>
                    {item.credentialType === 'StateLicense' && (
                      <label className="row">
                        <input
                          type="checkbox"
                          checked={item.acceptsCompactLicense}
                          onChange={(e) => patch(index, { acceptsCompactLicense: e.target.checked })}
                        />
                        Accepts a compact license
                      </label>
                    )}
                    {item.credentialType === 'Immunization' && (
                      <label className="row">
                        <input
                          type="checkbox"
                          checked={item.acceptsDeclination}
                          onChange={(e) => patch(index, { acceptsDeclination: e.target.checked })}
                        />
                        Accepts a declination with exemption
                      </label>
                    )}
                    <label className="row">
                      <input type="checkbox" checked={item.isOptional} onChange={(e) => patch(index, { isOptional: e.target.checked })} />
                      Optional
                    </label>
                  </div>
                  <label className="field">
                    <span>Notes (line {n})</span>
                    <input type="text" maxLength={500} value={item.notes ?? ''} onChange={(e) => patch(index, { notes: textOrNull(e.target.value) })} />
                  </label>
                  <div className="row">
                    <button type="button" className="btn small" aria-label={`Move line ${n} up`} disabled={index === 0} onClick={() => move(index, -1)}>
                      Up
                    </button>
                    <button type="button" className="btn small" aria-label={`Move line ${n} down`} disabled={index === items.length - 1} onClick={() => move(index, 1)}>
                      Down
                    </button>
                    <button type="button" className="btn small danger" aria-label={`Remove line ${n}`} onClick={() => setItems((c) => c.filter((_, i) => i !== index))}>
                      Remove
                    </button>
                  </div>
                </li>
              )
            })}
          </ol>
          <datalist id="requirement-sub-types">
            {SUB_TYPE_SUGGESTIONS.map((t) => (
              <option key={t} value={t} />
            ))}
          </datalist>
          <button type="button" className="btn" onClick={() => setItems((c) => [...c, blank()])}>
            Add a line
          </button>
          {fieldError(mutation.error, 'items') && <span className="error">{fieldError(mutation.error, 'items')}</span>}
        </fieldset>

        {mutation.error ? <ErrorNotice error={mutation.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={mutation.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={mutation.isPending}>
            {mutation.isPending ? 'Saving…' : editing ? 'Save changes' : 'Create set'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
