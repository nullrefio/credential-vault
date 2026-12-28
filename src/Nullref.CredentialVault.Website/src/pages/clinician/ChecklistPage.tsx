import { useEffect, useMemo, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ErrorNotice, PageHead } from '../../components/ui'
import { SkeletonList } from '../../components/Skeleton'
import { SignDialog } from '../../components/vault/SignDialog'
import { StatusBadge } from '../../components/StatusBadge'
import { useMe } from '../../auth/auth'
import { useChecklist, useSaveChecklistAnswers, useSubmitChecklist } from '../../lib/queries'
import { CHECKLIST_STATUS, FREQUENCIES, RATING_LABELS } from '../../lib/status'
import type { ChecklistAnswer } from '../../lib/types'

/**
 * A clinician fills in a skills checklist one section at a time. Answers are saved as they go, so closing the page loses nothing;
 * the last screen reviews every answer and asks for a signature.
 */
export default function ChecklistPage() {
  const { checklistAssignmentId = '' } = useParams()
  const me = useMe()
  const query = useChecklist(checklistAssignmentId)
  const save = useSaveChecklistAnswers(checklistAssignmentId)
  const submit = useSubmitChecklist(checklistAssignmentId)
  const [step, setStep] = useState(0)
  const [signing, setSigning] = useState(false)
  const [local, setLocal] = useState<Record<string, ChecklistAnswer>>({})
  const seeded = useRef(false)
  const pending = useRef<Record<string, ChecklistAnswer>>({})
  const timer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined)

  const data = query.data
  useEffect(() => {
    if (data && !seeded.current) {
      seeded.current = true
      setLocal(Object.fromEntries((data.answers ?? []).map((a) => [a.itemKey, a])))
    }
  }, [data])

  const sections = useMemo(() => data?.sections ?? [], [data])
  const editable = data?.status === 'Sent' || data?.status === 'InProgress'
  const total = sections.reduce((n, s) => n + s.items.length, 0)
  const answered = sections.reduce(
    (n, s) => n + s.items.filter((i) => local[i.key]?.rating).length,
    0,
  )

  const flush = () => {
    clearTimeout(timer.current)
    const batch = Object.values(pending.current)
    pending.current = {}
    if (batch.length > 0) save.mutate(batch)
  }
  // Leaving the page flushes what is waiting.
  useEffect(() => () => flush(), []) // eslint-disable-line react-hooks/exhaustive-deps

  const set = (key: string, patch: Partial<ChecklistAnswer>) => {
    const next: ChecklistAnswer = {
      itemKey: key,
      rating: local[key]?.rating ?? 0,
      frequency: local[key]?.frequency ?? null,
      ...patch,
    }
    setLocal((old) => ({ ...old, [key]: next }))
    // The server needs a rating between 1 and 4; a frequency chosen first waits for the rating.
    if (next.rating >= 1) {
      pending.current[key] = next
      clearTimeout(timer.current)
      timer.current = setTimeout(flush, 600)
    }
  }

  if (query.isPending) return <SkeletonList rows={5} label="Loading your checklist" />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />
  if (!data) return null
  if (data.clinicianId !== me.clinicianId)
    return <ErrorNotice error={new Error('This checklist is not yours.')} />

  const onReview = step >= sections.length
  const section = sections[step]

  return (
    <>
      <PageHead
        title={data.templateName}
        subtitle={
          <>
            <StatusBadge display={CHECKLIST_STATUS[data.status]} /> Rate your own experience with
            each skill. Be honest: this goes on your file and to the facilities you work for.
          </>
        }
        actions={
          <Link className="btn" to="/me">
            Back to my page
          </Link>
        }
      />

      {data.reviewNote && data.status === 'InProgress' && (
        <div role="status" className="notice">
          <strong>Your recruiter sent this back:</strong> {data.reviewNote}
        </div>
      )}

      {data.status === 'Submitted' && (
        <p role="status">You signed this checklist. Your credentialer will review it.</p>
      )}
      {data.status === 'Reviewed' && (
        <p role="status">This checklist is on your file. Thank you.</p>
      )}

      <div
        className="checklist-progress"
        role="progressbar"
        aria-valuemin={0}
        aria-valuemax={total}
        aria-valuenow={answered}
        aria-label="Skills rated"
      >
        <span style={{ width: `${total === 0 ? 0 : (answered / total) * 100}%` }} />
      </div>
      <p className="muted small">
        {answered} of {total} skills rated
        {save.isPending ? ' · saving…' : save.isSuccess ? ' · saved' : ''}
      </p>
      {save.isError && <ErrorNotice error={save.error} />}

      {!onReview && section && (
        <section aria-labelledby="section-heading">
          <h2 id="section-heading">
            {section.title}{' '}
            <span className="muted small">
              (section {step + 1} of {sections.length})
            </span>
          </h2>
          {section.items.map((item) => (
            <fieldset key={item.key} className="rating-group" disabled={!editable}>
              <legend>{item.text}</legend>
              {[1, 2, 3, 4].map((n) => (
                <label key={n}>
                  <input
                    type="radio"
                    name={`rate-${item.key}`}
                    checked={local[item.key]?.rating === n}
                    onChange={() => set(item.key, { rating: n })}
                  />
                  {n} &middot; {RATING_LABELS[n]}
                </label>
              ))}
              <label>
                How often
                <select
                  value={local[item.key]?.frequency ?? ''}
                  onChange={(e) => set(item.key, { frequency: e.target.value || null })}
                  aria-label={`How often: ${item.text}`}
                >
                  {FREQUENCIES.map((f) => (
                    <option key={f} value={f}>
                      {f === '' ? '—' : f}
                    </option>
                  ))}
                </select>
              </label>
            </fieldset>
          ))}
        </section>
      )}

      {onReview && (
        <section aria-labelledby="review-heading">
          <h2 id="review-heading">Review your answers</h2>
          {sections.map((s, i) => (
            <div key={s.title}>
              <h3>
                {s.title}{' '}
                <button type="button" className="link" onClick={() => setStep(i)}>
                  Change
                </button>
              </h3>
              <div className="table-wrap">
                <table className="data">
                  <caption className="sr-only">{s.title}</caption>
                  <thead>
                    <tr>
                      <th scope="col">Skill</th>
                      <th scope="col">Rating</th>
                    </tr>
                  </thead>
                  <tbody>
                    {s.items.map((it) => (
                      <tr key={it.key}>
                        <td>{it.text}</td>
                        <td>
                          {local[it.key]?.rating
                            ? `${local[it.key].rating} · ${RATING_LABELS[local[it.key].rating]}`
                            : 'Not rated'}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          ))}
        </section>
      )}

      {editable && (
        <div className="row between">
          <button
            type="button"
            className="btn"
            onClick={() => {
              flush()
              setStep(Math.max(0, step - 1))
            }}
            disabled={step === 0}
          >
            Back
          </button>
          {onReview ? (
            <button
              type="button"
              className="btn primary"
              disabled={answered < total}
              onClick={() => {
                flush()
                setSigning(true)
              }}
            >
              {answered < total ? `Rate ${total - answered} more to sign` : 'Sign and submit'}
            </button>
          ) : (
            <button
              type="button"
              className="btn primary"
              onClick={() => {
                flush()
                setStep(step + 1)
              }}
            >
              {step === sections.length - 1 ? 'Review' : 'Next section'}
            </button>
          )}
        </div>
      )}

      {signing && (
        <SignDialog
          title="Sign your checklist"
          consentText="I confirm these ratings are an honest account of my experience with each skill. I agree to sign electronically by typing my name."
          confirmLabel="Sign and submit"
          initialName={me.displayName}
          busy={submit.isPending}
          error={submit.error}
          onClose={() => setSigning(false)}
          onSign={(value) => submit.mutate(value, { onSuccess: () => setSigning(false) })}
        >
          <p>
            You are signing {data.templateName}: {answered} skills rated.
          </p>
        </SignDialog>
      )}
    </>
  )
}
