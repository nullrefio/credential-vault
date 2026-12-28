import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ErrorNotice, Field, fieldError } from '../components/ui'
import { forgotPassword, resetPassword } from '../lib/api'

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [busy, setBusy] = useState(false)
  const [sent, setSent] = useState(false)
  const [error, setError] = useState<unknown>(null)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await forgotPassword(email)
      setSent(true)
    } catch (e) {
      setError(e)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="centered card">
      <h1>Reset your password</h1>
      {sent ? (
        <>
          {/* The API answers the same whether or not the address is on file, and so does this page. */}
          <div className="notice good" role="status">
            If that address belongs to an account, a reset link is on its way.
          </div>
          <p style={{ marginTop: '1rem' }}>
            <Link to="/login">Back to sign in</Link>
          </p>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          <Field label="Email" error={fieldError(error, 'email')}>
            {(props) => <input {...props} type="email" autoComplete="username" value={email} onChange={(e) => setEmail(e.target.value)} required />}
          </Field>
          {error ? <ErrorNotice error={error} /> : null}
          <div className="row between" style={{ marginTop: '1rem' }}>
            <Link to="/login">Back to sign in</Link>
            <button type="submit" className="btn primary" disabled={busy || !email}>
              {busy ? 'Sending\u2026' : 'Send reset link'}
            </button>
          </div>
        </form>
      )}
    </div>
  )
}

export function ResetPasswordPage() {
  const [params] = useSearchParams()
  const token = params.get('token') ?? ''
  // A setup or reset link carries the address it was issued to; if it was lost, ask for it.
  const emailFromLink = params.get('email') ?? ''
  const [typedEmail, setTypedEmail] = useState('')
  const email = emailFromLink || typedEmail
  const [password, setPassword] = useState('')
  const [again, setAgain] = useState('')
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState(false)
  const [error, setError] = useState<unknown>(null)

  const mismatch = again !== '' && again !== password

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await resetPassword(email.trim(), token, password)
      setDone(true)
    } catch (e) {
      setError(e)
    } finally {
      setBusy(false)
    }
  }

  if (!token) {
    return (
      <div className="centered card">
        <h1>Reset your password</h1>
        <div className="notice error" role="alert">
          This reset link is incomplete. Request a new one.
        </div>
        <p style={{ marginTop: '1rem' }}>
          <Link to="/forgot-password">Request a new link</Link>
        </p>
      </div>
    )
  }

  return (
    <div className="centered card">
      <h1>Choose a new password</h1>
      {done ? (
        <>
          <div className="notice good" role="status">
            Your password has been changed.
          </div>
          <p style={{ marginTop: '1rem' }}>
            <Link to="/login">Sign in</Link>
          </p>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          {!emailFromLink && (
            <Field label="Email" hint="The address this link was sent to." error={fieldError(error, 'email')}>
              {(props) => <input {...props} type="email" autoComplete="username" value={typedEmail} onChange={(e) => setTypedEmail(e.target.value)} required />}
            </Field>
          )}
          <Field label="New password" hint="At least 10 characters, with a letter and a number." error={fieldError(error, 'newPassword')}>
            {(props) => <input {...props} type="password" autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} required />}
          </Field>
          <Field label="Repeat the new password" error={mismatch ? 'The two passwords do not match.' : undefined}>
            {(props) => <input {...props} type="password" autoComplete="new-password" value={again} onChange={(e) => setAgain(e.target.value)} required />}
          </Field>
          {error ? <ErrorNotice error={error} /> : null}
          <div className="row" style={{ marginTop: '1rem', justifyContent: 'flex-end' }}>
            <button type="submit" className="btn primary" disabled={busy || !email.trim() || !password || mismatch || !again}>
              {busy ? 'Saving\u2026' : 'Change password'}
            </button>
          </div>
        </form>
      )}
    </div>
  )
}
