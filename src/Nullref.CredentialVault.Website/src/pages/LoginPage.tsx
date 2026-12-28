import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/auth'
import { homePath } from '../lib/permissions'
import { Seal } from '../components/Seal'
import { ErrorNotice, Field } from '../components/ui'
import { ApiError } from '../lib/api'
import { DEMO_ACCOUNTS, DEMO_MODE, DEMO_PASSWORD, demoAccount } from '../lib/demo'

export default function LoginPage() {
  const { state, signIn } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [params] = useSearchParams()
  // In demo mode the form starts filled in, so the first press of "Sign in" already works.
  const [email, setEmail] = useState(DEMO_MODE ? DEMO_ACCOUNTS[0].email : '')
  const [password, setPassword] = useState(DEMO_MODE ? DEMO_PASSWORD : '')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<unknown>(null)
  const autoSigned = useRef(false)

  async function signInWith(address: string, secret: string) {
    setBusy(true)
    setError(null)
    try {
      const me = await signIn(address, secret)
      const from = (location.state as { from?: string } | null)?.from
      navigate(me.role !== 'clinician' && from?.startsWith('/staff') ? from : homePath(me), { replace: true })
    } catch (e) {
      // One message for every failed sign-in: the API deliberately does not say whether the address exists.
      setError(e instanceof ApiError && e.status === 401 ? new Error('That email and password do not match an active account.') : e)
    } finally {
      setBusy(false)
    }
  }

  // `/login?demo=admin` (the home page's button) signs straight in as that seeded account.
  const demoKey = params.get('demo')
  useEffect(() => {
    const account = DEMO_MODE ? demoAccount(demoKey) : undefined
    if (!account || autoSigned.current || state.status !== 'anonymous') return
    autoSigned.current = true
    setEmail(account.email)
    setPassword(DEMO_PASSWORD)
    void signInWith(account.email, DEMO_PASSWORD)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [demoKey, state.status])

  if (state.status === 'ready') return <Navigate to={homePath(state.me)} replace />

  function submit(event: FormEvent) {
    event.preventDefault()
    void signInWith(email, password)
  }

  return (
    <div className="auth-outer">
      <div className="auth">
        <aside className="auth-panel" aria-label="About Credential Vault">
          <Link to="/" className="brand">
            <Seal size={30} />
            Credential Vault
          </Link>
          <Seal size={160} className="big-seal" />
          <div>
            <h2>Every credential, checked and current.</h2>
            <p>Verify licenses against their sources, catch expiries early, and share a live record with the hospital that needs it.</p>
          </div>
        </aside>
        <main className="auth-form" id="main">
          <h1>{DEMO_MODE ? 'Try the demo' : 'Sign in'}</h1>
          {DEMO_MODE ? (
            <section className="demo-login" aria-labelledby="demo-title">
              <h2 id="demo-title" className="visually-hidden">
                Demo accounts
              </h2>
              <p className="muted">One click, no typing. Pick who you want to be; you get a short guide once you are in.</p>
              <button type="button" className="btn primary demo-main" disabled={busy} onClick={() => void signInWith(DEMO_ACCOUNTS[0].email, DEMO_PASSWORD)}>
                {busy ? 'Signing in…' : 'Start the demo as Admin'}
              </button>
              <p className="small muted demo-or">Or see it as someone else</p>
              <ul className="demo-roles">
                {DEMO_ACCOUNTS.slice(1).map((a) => (
                  <li key={a.key}>
                    <button type="button" className="btn" disabled={busy} onClick={() => void signInWith(a.email, DEMO_PASSWORD)}>
                      {a.label}
                    </button>
                    <span className="small muted">{a.blurb}</span>
                  </li>
                ))}
              </ul>
              {error ? <ErrorNotice error={error} /> : null}
              <div className="demo-manual">
                <h2>Or sign in with an email and password</h2>
                <LoginForm {...{ email, setEmail, password, setPassword, busy, error: null, submit }} />
              </div>
            </section>
          ) : (
            <>
              <p className="muted">Staff and clinicians sign in here.</p>
              <LoginForm {...{ email, setEmail, password, setPassword, busy, error, submit }} />
            </>
          )}
        </main>
      </div>
    </div>
  )
}

interface FormProps {
  email: string
  setEmail: (v: string) => void
  password: string
  setPassword: (v: string) => void
  busy: boolean
  error: unknown
  submit: (e: FormEvent) => void
}

function LoginForm({ email, setEmail, password, setPassword, busy, error, submit }: FormProps) {
  return (
    <form onSubmit={submit} noValidate>
      <Field label="Email">
        {(props) => <input {...props} type="email" autoComplete="username" value={email} onChange={(e) => setEmail(e.target.value)} required />}
      </Field>
      <Field label="Password">
        {(props) => (
          <input {...props} type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} required />
        )}
      </Field>
      {error ? <ErrorNotice error={error} /> : null}
      <div className="row between" style={{ marginTop: '1.25rem' }}>
        <Link to="/forgot-password">Forgot your password?</Link>
        <button type="submit" className="btn primary" disabled={busy || !email || !password}>
          {busy ? 'Signing in…' : 'Sign in'}
        </button>
      </div>
    </form>
  )
}
