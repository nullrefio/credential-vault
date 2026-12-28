import { useEffect, useState } from 'react'
import { Dialog, ErrorNotice, Field, fieldError } from '../ui'
import { typeLabel } from '../../lib/format'
import { useAcceptExtraction, useDismissExtraction, useExtraction } from '../../lib/queries'
import type { CredentialType, ExtractionField } from '../../lib/types'

/** Below this the reader is not sure and the person is asked to check the value. */
const SURE = 0.9

const TYPES: CredentialType[] = [
  'StateLicense',
  'BoardCertification',
  'DeaRegistration',
  'LifeSupportCertificate',
  'Immunization',
  'TbTest',
  'PhysicalExam',
  'FitTest',
  'ContinuingEducation',
  'SupportingDocument',
]

/** How sure the reader was, in words (never colour alone). Empty when the reader found nothing for this field. */
function sure(field: ExtractionField | null | undefined): string | undefined {
  if (!field) return undefined
  return field.confidence >= SURE
    ? '\u25CF Looks clear'
    : '\u25D0 Check this: the reader was not sure'
}

/**
 * "We read this from your document": what the reader found, filled in and editable, each value with how sure the reader was. Confirming writes
 * an ordinary credential that is still Unverified; nothing read from a file is ever treated as checked.
 */
export function ExtractionPanel({
  credentialDocumentId,
  fileName,
  onClose,
}: {
  credentialDocumentId: string
  fileName: string
  onClose: () => void
}) {
  const extraction = useExtraction(credentialDocumentId)
  const accept = useAcceptExtraction()
  const dismiss = useDismissExtraction()
  const read = extraction.data
  const [type, setType] = useState<CredentialType>('StateLicense')
  const [subType, setSubType] = useState('')
  const [number, setNumber] = useState('')
  const [state, setState] = useState('')
  const [body, setBody] = useState('')
  const [issued, setIssued] = useState('')
  const [expires, setExpires] = useState('')
  const [filled, setFilled] = useState(false)

  // Fill the fields once, the first time the reading arrives (state adjusted during render, not in an effect).
  if (read && !filled && read.status === 'Ready') {
    setFilled(true)
    setType(read.type ?? 'StateLicense')
    setSubType(read.subType?.value ?? '')
    setNumber(read.number?.value ?? '')
    setState(read.issuingState?.value ?? '')
    setBody(read.issuingBody?.value ?? '')
    setIssued(read.issueDate?.value ?? '')
    setExpires(read.expiryDate?.value ?? '')
  }

  // Nothing read, or the reading is not available to this person: say nothing and let them type the values themselves.
  useEffect(() => {
    if (extraction.isError || (read && read.status !== 'Ready')) onClose()
  }, [extraction.isError, read, onClose])

  if (!read || read.status !== 'Ready') return null

  return (
    <Dialog title="We read this from your document" onClose={onClose} wide>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          accept.mutate(
            {
              credentialDocumentId,
              type,
              subType: subType || null,
              number: number || null,
              issuingState: state || null,
              issuingBody: body || null,
              issueDate: issued || null,
              expiryDate: expires || null,
            },
            { onSuccess: onClose },
          )
        }}
      >
        <p>
          From <strong>{fileName}</strong>. Check each value against the document, fix anything that
          is wrong, then confirm. It is filed as <em>not yet verified</em> until your credentialing
          team checks it with the issuer.
        </p>
        <Field label="Type" error={fieldError(accept.error, 'type')}>
          {(f) => (
            <select {...f} value={type} onChange={(e) => setType(e.target.value as CredentialType)}>
              {TYPES.map((t) => (
                <option key={t} value={t}>
                  {typeLabel(t)}
                </option>
              ))}
            </select>
          )}
        </Field>
        <Field
          label="Sub-type"
          hint={sure(read.subType)}
          error={fieldError(accept.error, 'subType')}
        >
          {(f) => (
            <input
              {...f}
              type="text"
              value={subType}
              maxLength={50}
              onChange={(e) => setSubType(e.target.value)}
            />
          )}
        </Field>
        <Field label="Number" hint={sure(read.number)} error={fieldError(accept.error, 'number')}>
          {(f) => (
            <input
              {...f}
              type="text"
              value={number}
              maxLength={100}
              onChange={(e) => setNumber(e.target.value)}
            />
          )}
        </Field>
        <Field
          label="State"
          hint={sure(read.issuingState)}
          error={fieldError(accept.error, 'issuingState')}
        >
          {(f) => (
            <input
              {...f}
              type="text"
              value={state}
              maxLength={2}
              onChange={(e) => setState(e.target.value.toUpperCase())}
            />
          )}
        </Field>
        <Field
          label="Issued by"
          hint={sure(read.issuingBody)}
          error={fieldError(accept.error, 'issuingBody')}
        >
          {(f) => (
            <input
              {...f}
              type="text"
              value={body}
              maxLength={200}
              onChange={(e) => setBody(e.target.value)}
            />
          )}
        </Field>
        <Field
          label="Issue date"
          hint={sure(read.issueDate)}
          error={fieldError(accept.error, 'issueDate')}
        >
          {(f) => (
            <input {...f} type="date" value={issued} onChange={(e) => setIssued(e.target.value)} />
          )}
        </Field>
        <Field
          label="Expiry date"
          hint={sure(read.expiryDate)}
          error={fieldError(accept.error, 'expiryDate')}
        >
          {(f) => (
            <input
              {...f}
              type="date"
              value={expires}
              onChange={(e) => setExpires(e.target.value)}
            />
          )}
        </Field>
        {accept.error ? <ErrorNotice error={accept.error} /> : null}
        <div className="dialog-actions">
          <button
            type="button"
            className="btn"
            disabled={accept.isPending || dismiss.isPending}
            onClick={() => dismiss.mutate(credentialDocumentId, { onSuccess: onClose })}
          >
            I&rsquo;ll type it myself
          </button>
          <button type="submit" className="btn primary" disabled={accept.isPending}>
            {accept.isPending ? 'Saving…' : 'Looks right'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
