import { useState, type FormEvent } from 'react'
import { ErrorNotice, Field, fieldError, Dialog, useSubmitOnce } from '../ui'
import { dateOrNull, textOrNull, typeLabel } from '../../lib/format'
import { useCompactJurisdictions, useCreateCredential, useHealthItemTypes, useUpdateCredential } from '../../lib/queries'
import { CREDENTIAL_TYPES, HEALTH_RESULT_LABELS, HEALTH_TYPES, RESULTS_FOR_TYPE, SUB_TYPE_SUGGESTIONS } from '../../lib/status'
import type { Credential, CredentialType, HealthResult } from '../../lib/types'

/** Add a credential (no `credential`) or edit one's details (with it). The type is fixed once created. */
export function CredentialFormDialog({
  clinicianId,
  credential,
  types = CREDENTIAL_TYPES,
  onClose,
}: {
  clinicianId: string
  credential?: Credential
  /** The types the picker offers; the health tab offers only health and screening items. */
  types?: readonly CredentialType[]
  onClose: () => void
}) {
  const once = useSubmitOnce()
  const create = useCreateCredential()
  const update = useUpdateCredential()
  const editing = credential !== undefined
  const mutation = editing ? update : create

  const [type, setType] = useState<CredentialType>(credential?.type ?? types[0] ?? 'StateLicense')
  const [subType, setSubType] = useState(credential?.subType ?? '')
  const [issuingBody, setIssuingBody] = useState(credential?.issuingBody ?? '')
  const [issuingState, setIssuingState] = useState(credential?.issuingState ?? '')
  const [number, setNumber] = useState(credential?.number ?? '')
  const [issueDate, setIssueDate] = useState(credential?.issueDate ?? '')
  const [expiryDate, setExpiryDate] = useState(credential?.expiryDate ?? '')
  const [result, setResult] = useState<HealthResult | ''>(credential?.result && credential.result !== 'Unknown' ? credential.result : '')
  const [resultDate, setResultDate] = useState(credential?.resultDate ?? '')
  const [isMultistate, setIsMultistate] = useState(credential?.isMultistate ?? false)

  // Offered only where it can be true: a nurse license from a state that has put the compact into effect.
  const compact = useCompactJurisdictions()
  const homeState = issuingState.trim().toUpperCase()
  const inCompact = (compact.data?.items ?? []).some((j) => j.stateCode === homeState && j.implementationStatus === 'Implemented')
  const nurseSubType = ['', 'RN', 'LPN', 'LVN'].includes(subType.trim().toUpperCase())
  const canBeMultistate = (editing ? credential.type : type) === 'StateLicense' && inCompact && nurseSubType

  // A health or screening item records what the result was and when; the type's rule then works out the expiry.
  const effectiveType = editing ? credential.type : type
  const isHealth = HEALTH_TYPES.includes(effectiveType)
  const healthTypes = useHealthItemTypes()
  const subTypeChoices = isHealth
    ? (healthTypes.data?.items ?? []).filter((t) => t.credentialType === effectiveType && t.isActive).map((t) => t.subType)
    : SUB_TYPE_SUGGESTIONS

  function submit(event: FormEvent) {
    event.preventDefault()
    const details = {
      subType: textOrNull(subType),
      issuingBody: textOrNull(issuingBody),
      issuingState: textOrNull(issuingState)?.toUpperCase() ?? null,
      number: textOrNull(number),
      issueDate: dateOrNull(issueDate),
      expiryDate: dateOrNull(expiryDate),
      isMultistate: canBeMultistate && isMultistate,
      result: isHealth && result !== '' ? result : null,
      resultDate: isHealth ? dateOrNull(resultDate) : null,
    }
    if (credential) {
      once((done) => update.mutate({ credentialId: credential.credentialId, ...details }, { onSuccess: onClose, onSettled: done }))
    } else {
      once((done) => create.mutate({ clinicianId, type, ...details }, { onSuccess: onClose, onSettled: done }))
    }
  }

  return (
    <Dialog title={editing ? 'Edit credential' : 'Add a credential'} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        {editing ? (
          <p>
            <strong>{typeLabel(credential.type)}</strong>
          </p>
        ) : (
          <Field label="Type" error={fieldError(mutation.error, 'type')}>
            {(props) => (
              <select {...props} value={type} onChange={(e) => setType(e.target.value as CredentialType)}>
                {types.map((t) => (
                  <option key={t} value={t}>
                    {typeLabel(t)}
                  </option>
                ))}
              </select>
            )}
          </Field>
        )}
        <div className="form-grid">
          <Field label="Sub-type" hint="For example ACLS or BLS. Facilities ask for these by name." error={fieldError(mutation.error, 'subType')}>
            {(props) => (
              <>
                <input {...props} type="text" list="sub-type-suggestions" value={subType} maxLength={50} onChange={(e) => setSubType(e.target.value)} />
                <datalist id="sub-type-suggestions">
                  {subTypeChoices.map((t) => (
                    <option key={t} value={t} />
                  ))}
                </datalist>
              </>
            )}
          </Field>
          <span />
          <Field label="Issued by" error={fieldError(mutation.error, 'issuingBody')}>
            {(props) => <input {...props} type="text" value={issuingBody} maxLength={200} onChange={(e) => setIssuingBody(e.target.value)} />}
          </Field>
          <Field label="State" hint="Two letters; required for a state license." error={fieldError(mutation.error, 'issuingState')}>
            {(props) => <input {...props} type="text" value={issuingState} maxLength={2} onChange={(e) => setIssuingState(e.target.value)} />}
          </Field>
          <Field label="Number" error={fieldError(mutation.error, 'number')}>
            {(props) => <input {...props} type="text" value={number} maxLength={100} onChange={(e) => setNumber(e.target.value)} />}
          </Field>
          {canBeMultistate ? (
            <label className="row">
              <input type="checkbox" checked={isMultistate} onChange={(e) => setIsMultistate(e.target.checked)} />
              Multistate license (Nurse Licensure Compact)
            </label>
          ) : (
            <span />
          )}
          {isHealth && (
            <>
              <Field label="Result" hint="Leave empty until a result is back." error={fieldError(mutation.error, 'result')}>
                {(props) => (
                  <select {...props} value={result} onChange={(e) => setResult(e.target.value as HealthResult | '')}>
                    <option value="">No result yet</option>
                    {(RESULTS_FOR_TYPE[effectiveType] ?? []).map((r) => (
                      <option key={r} value={r}>
                        {HEALTH_RESULT_LABELS[r]}
                      </option>
                    ))}
                  </select>
                )}
              </Field>
              <Field label="Result date" hint="The expiry is worked out from this day when you leave it empty." error={fieldError(mutation.error, 'resultDate')}>
                {(props) => <input {...props} type="date" value={resultDate} onChange={(e) => setResultDate(e.target.value)} />}
              </Field>
            </>
          )}
          <Field label="Issue date" error={fieldError(mutation.error, 'issueDate')}>
            {(props) => <input {...props} type="date" value={issueDate} onChange={(e) => setIssueDate(e.target.value)} />}
          </Field>
          <Field label="Expiry date" error={fieldError(mutation.error, 'expiryDate')}>
            {(props) => <input {...props} type="date" value={expiryDate} onChange={(e) => setExpiryDate(e.target.value)} />}
          </Field>
        </div>
        {mutation.error ? <ErrorNotice error={mutation.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={mutation.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={mutation.isPending}>
            {mutation.isPending ? 'Saving\u2026' : editing ? 'Save changes' : 'Add credential'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
