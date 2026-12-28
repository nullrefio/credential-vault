import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { ErrorNotice, Field, fieldError } from '../components/ui'
import { FormCardSkeleton } from '../components/PageSkeletons'
import { ApiError } from '../lib/api'
import { formatDateTime, textOrNull } from '../lib/format'
import { useReferenceForm, useSubmitReference } from '../lib/queries'

const DURATIONS = ['Under a year', '1 to 2 years', '3 to 5 years', 'More than 5 years']

/** The page behind a reference-request email. No sign-in; the secret is the token in the address. */
export default function RefereeFormPage() {
  const { token = '' } = useParams()
  const form = useReferenceForm(token)
  const submit = useSubmitReference()

  const [relationship, setRelationship] = useState('')
  const [howLong, setHowLong] = useState('')
  const [rating, setRating] = useState('')
  const [recommend, setRecommend] = useState<'yes' | 'no' | ''>('')
  const [comments, setComments] = useState('')
  const [declined, setDeclined] = useState(false)
  const [empty, setEmpty] = useState(false)

  if (form.isPending) return <FormCardSkeleton label="Opening the reference form" width={640} fields={5} />

  if (form.isError) {
    const refused = form.error instanceof ApiError && form.error.status === 401
    return refused ? (
      <div className="centered card">
        <h1>This link cannot be opened</h1>
        <p className="muted">The link is not valid, has expired, or has already been used.</p>
      </div>
    ) : (
      <ErrorNotice error={form.error} onRetry={() => form.refetch()} />
    )
  }

  if (submit.isSuccess) {
    return (
      <div className="centered card">
        <h1>Thank you</h1>
        <div className="notice good" role="status">
          {declined ? 'Your decision has been recorded.' : 'Your reference has been sent.'} You can close this page.
        </div>
      </div>
    )
  }

  const data = form.data

  function onSubmit(event: { preventDefault(): void }, decline: boolean) {
    event.preventDefault()
    // A reference with nothing in it is not a reference. Declining is the way to say no.
    if (!decline && !relationship.trim() && !howLong && !rating && !recommend && !comments.trim()) {
      setEmpty(true)
      return
    }
    setEmpty(false)
    setDeclined(decline)
    submit.mutate({
      token,
      declined: decline,
      relationship: decline ? null : textOrNull(relationship),
      howLong: decline ? null : textOrNull(howLong),
      rating: decline || rating === '' ? null : Number(rating),
      wouldRecommend: decline || recommend === '' ? null : recommend === 'yes',
      comments: decline ? null : textOrNull(comments),
    })
  }

  return (
    <div className="centered card" style={{ maxWidth: 640 }}>
      <h1>Reference for {data.clinicianName}</h1>
      <p className="muted">
        Hello {data.refereeName}. {data.clinicianName}
        {data.profession ? ` (${data.profession})` : ''} has asked you to give a professional reference. Please answer only
        from your own knowledge of their work. This link stops working on {formatDateTime(data.expiresTimestamp)}.
      </p>
      <form onSubmit={(e) => onSubmit(e, false)} noValidate>
        <Field label="How do you know them?" error={fieldError(submit.error, 'relationship')}>
          {(props) => (
            <input {...props} type="text" value={relationship} maxLength={200} onChange={(e) => setRelationship(e.target.value)} placeholder="For example: I was their medical director" />
          )}
        </Field>
        <div className="form-grid">
          <Field label="For how long?" error={fieldError(submit.error, 'howLong')}>
            {(props) => (
              <select {...props} value={howLong} onChange={(e) => setHowLong(e.target.value)}>
                <option value="">Choose&hellip;</option>
                {DURATIONS.map((d) => (
                  <option key={d}>{d}</option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Overall rating" hint="1 is poor, 5 is excellent." error={fieldError(submit.error, 'rating')}>
            {(props) => (
              <select {...props} value={rating} onChange={(e) => setRating(e.target.value)}>
                <option value="">Choose&hellip;</option>
                {[5, 4, 3, 2, 1].map((n) => (
                  <option key={n} value={n}>
                    {n}
                  </option>
                ))}
              </select>
            )}
          </Field>
        </div>
        <fieldset style={{ border: 'none', padding: 0, margin: '0 0 0.75rem' }}>
          <legend style={{ fontWeight: 600, fontSize: '0.9rem' }}>Would you recommend them?</legend>
          <div className="row">
            <label>
              <input type="radio" name="recommend" checked={recommend === 'yes'} onChange={() => setRecommend('yes')} /> Yes
            </label>
            <label>
              <input type="radio" name="recommend" checked={recommend === 'no'} onChange={() => setRecommend('no')} /> No
            </label>
          </div>
        </fieldset>
        <Field label="Comments" hint="Plain text only." error={fieldError(submit.error, 'comments')}>
          {(props) => <textarea {...props} value={comments} maxLength={4000} onChange={(e) => setComments(e.target.value)} />}
        </Field>
        {empty ? (
          <div className="notice error" role="alert">
            Answer at least one question, or choose &ldquo;I would rather not give a reference&rdquo;.
          </div>
        ) : null}
        {submit.error ? <ErrorNotice error={submit.error} /> : null}
        <div className="row between" style={{ marginTop: '1rem' }}>
          <button type="button" className="btn" disabled={submit.isPending} onClick={(e) => onSubmit(e, true)}>
            I would rather not give a reference
          </button>
          <button type="submit" className="btn primary" disabled={submit.isPending}>
            {submit.isPending ? 'Sending\u2026' : 'Send reference'}
          </button>
        </div>
      </form>
    </div>
  )
}
