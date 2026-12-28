import { useState, type FormEvent } from 'react'
import { ErrorNotice, Field, fieldError, PageHead } from '../../components/ui'
import { SkeletonList } from '../../components/Skeleton'
import { useToast } from '../../components/Toast'
import { useMe } from '../../auth/auth'
import { formatDateTime } from '../../lib/format'
import { useContactPreference, useUpdateContactPreference } from '../../lib/queries'
import type { ContactPreference } from '../../lib/types'

/** A clinician's own choices about being contacted. Texts are off until they switch them on, and the wording they agree to is kept. */
export default function SettingsPage() {
  const me = useMe()
  const clinicianId = me.clinicianId ?? ''
  const preference = useContactPreference(clinicianId)

  return (
    <>
      <PageHead title="Settings" subtitle="Choose how Credential Vault contacts you." />
      {preference.isPending ? (
        <SkeletonList rows={3} label="Loading your settings" />
      ) : preference.isError ? (
        <ErrorNotice error={preference.error} onRetry={() => preference.refetch()} />
      ) : (
        <Form key={`${preference.data.emailOptIn}-${preference.data.smsOptIn}`} clinicianId={clinicianId} preference={preference.data} />
      )}
    </>
  )
}

function Form({ clinicianId, preference }: { clinicianId: string; preference: ContactPreference }) {
  const update = useUpdateContactPreference()
  const toast = useToast()
  const [email, setEmail] = useState(preference.emailOptIn)
  const [sms, setSms] = useState(preference.smsOptIn)
  const [phone, setPhone] = useState('')

  function save(event: FormEvent) {
    event.preventDefault()
    update.mutate(
      { clinicianId, emailOptIn: email, smsOptIn: sms, phone: phone.trim() || null },
      {
        onSuccess: () => {
          setPhone('')
          toast('Your settings were saved')
        },
      },
    )
  }

  return (
    <form onSubmit={save} noValidate className="stack" style={{ maxWidth: 640 }}>
      <section aria-labelledby="email-pref">
        <h2 id="email-pref">Email</h2>
        <label className="row">
          <input type="checkbox" checked={email} onChange={(e) => setEmail(e.target.checked)} />
          Email me reminders and requests
        </label>
        <p className="muted small">Password resets and security messages are always sent.</p>
      </section>

      <section aria-labelledby="sms-pref">
        <h2 id="sms-pref">Text messages</h2>
        <Field
          label="Mobile number"
          error={fieldError(update.error, 'phone')}
          hint={preference.phoneMasked ? `On file: ${preference.phoneMasked}. Enter a new number to replace it.` : 'Add a number to get texts.'}
        >
          {(props) => <input {...props} type="tel" autoComplete="tel" value={phone} maxLength={50} onChange={(e) => setPhone(e.target.value)} />}
        </Field>
        <label className="row">
          <input type="checkbox" checked={sms} onChange={(e) => setSms(e.target.checked)} />
          Text me reminders and requests
        </label>
        <p className="consent">{preference.smsConsentText}</p>
        {preference.smsOptInTimestamp && preference.smsOptIn && (
          <p className="muted small">You agreed on {formatDateTime(preference.smsOptInTimestamp)}.</p>
        )}
        {preference.smsOptOutTimestamp && !preference.smsOptIn && (
          <p className="muted small">Texts were switched off on {formatDateTime(preference.smsOptOutTimestamp)}.</p>
        )}
      </section>

      {update.error ? <ErrorNotice error={update.error} /> : null}
      <div>
        <button type="submit" className="btn primary" disabled={update.isPending}>
          {update.isPending ? 'Saving…' : 'Save settings'}
        </button>
      </div>
    </form>
  )
}
