import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth, useMe } from '../auth/auth'
import { can } from '../lib/permissions'
import type { Permission } from '../lib/types'

/**
 * The demo tour: a small panel in the corner of every signed-in screen that lists what to try, ticks each step off as the visitor
 * opens that screen, and can be put away. Only rendered in demo mode (see `lib/demo.ts`). Progress lives in localStorage, which
 * may be unavailable, so every access is guarded and the guide still works without it.
 */
interface Step {
  to: string
  title: string
  body: string
  permission?: Permission
  exact?: boolean
}

const STAFF_STEPS: Step[] = [
  { to: '/staff', exact: true, title: 'Read the day at a glance', body: 'The dashboard shows what is expiring, what is waiting for a check, and any exclusion-list hits. Click a figure to jump to those items.' },
  { to: '/staff/verification', permission: 'VerificationView', title: 'Verify a license', body: 'Press Verify on an item, record the result and attach the evidence. A credential is never marked Verified without a check behind it. (Credentialer and Admin seats can record results.)' },
  { to: '/staff/clinicians', permission: 'ClinicianView', title: 'Open a clinician', body: 'Search the list and open a clinician. Their credentials, documents, exclusion checks, references and packets are all in one place.' },
  { to: '/staff/insights', permission: 'InsightsView', title: 'See what the owner sees', body: 'Ready to work, revenue at risk and time to clear, with a sparkline for each. Click a figure to see the placements behind it.' },
  { to: '/staff/assignments', permission: 'AssignmentView', title: 'Open an assignment', body: 'Each requirement of the facility is checked against the clinician. Open a Not ready assignment to see the gaps, then press Request missing items.' },
  { to: '/staff/messages', permission: 'MessageView', title: 'Follow the messages', body: 'Reminders and requests go out by email and text. Each shows whether it was delivered, and a bounce is flagged.' },
  { to: '/staff/alerts', permission: 'AlertView', title: 'Work the alerts', body: 'Expiries at 90, 60, 30 and 7 days, license changes and exclusion hits each raise one alert. Acknowledge them as you handle them.' },
  { to: '/staff/packets', permission: 'PacketView', title: 'Share a packet with a hospital', body: 'Pick a clinician and their verified credentials, then create the link. It is shown once. Open it in a private window to see what the hospital sees, then revoke it.' },
  { to: '/staff/seats', permission: 'StaffView', title: 'Manage staff seats', body: 'Admins add seats and issue one-time setup links. Try the Viewer account to see how a read-only seat differs.' },
]

const CLINICIAN_STEPS: Step[] = [
  { to: '/me', exact: true, title: 'See what needs attention', body: 'The clinician sees which credentials are missing, expiring or expired, and uploads the renewed document themselves. A skills checklist waiting for a signature is opened and signed from here too.' },
]

const KEY = 'credentialvault:demo-guide'

interface Saved {
  done: string[]
  open: boolean
}

function load(): Saved {
  try {
    const raw = window.localStorage.getItem(KEY)
    if (raw) {
      const v = JSON.parse(raw) as Partial<Saved>
      return { done: Array.isArray(v.done) ? v.done : [], open: v.open !== false }
    }
  } catch {
    /* storage unavailable: start fresh */
  }
  return { done: [], open: true }
}

function matches(step: Step, path: string) {
  return step.exact ? path === step.to : path === step.to || path.startsWith(step.to + '/')
}

export function DemoGuide() {
  const me = useMe()
  const { signOut } = useAuth()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const [saved, setSaved] = useState<Saved>(load)

  const all = me.role === 'clinician' ? CLINICIAN_STEPS : STAFF_STEPS
  const steps = all.filter((s) => !s.permission || can(me, s.permission))

  const persist = setSaved

  // Keep the saved progress in step with the state. Reading and writing storage is guarded because it can be unavailable.
  useEffect(() => {
    try {
      window.localStorage.setItem(KEY, JSON.stringify(saved))
    } catch {
      /* ignore */
    }
  }, [saved])

  // Opening a screen counts as having visited it. Adjusted while rendering (React's "derive state from props" pattern), not in an effect.
  const [lastPath, setLastPath] = useState('')
  if (pathname !== lastPath) {
    setLastPath(pathname)
    const hit = steps.find((s) => matches(s, pathname))
    if (hit && !saved.done.includes(hit.to)) setSaved({ ...saved, done: [...saved.done, hit.to] })
  }

  const doneCount = steps.filter((s) => saved.done.includes(s.to)).length

  if (!saved.open) {
    return (
      <button type="button" className="demo-fab btn primary" onClick={() => persist({ ...saved, open: true })}>
        Demo guide <span className="demo-count">{doneCount}/{steps.length}</span>
      </button>
    )
  }

  const next = steps.find((s) => !saved.done.includes(s.to))

  return (
    <aside className="demo-guide" aria-label="Demo guide">
      <div className="row between">
        <h2>Demo guide</h2>
        <button type="button" className="btn small" onClick={() => persist({ ...saved, open: false })}>
          Hide
        </button>
      </div>
      <p className="small muted">
        You are signed in as <b>{me.displayName}</b> ({me.role === 'clinician' ? 'clinician' : `${me.seatRole ?? 'staff'} role`}), on invented data. {doneCount} of {steps.length} steps seen.
      </p>
      <ol className="demo-steps">
        {steps.map((s) => {
          const done = saved.done.includes(s.to)
          const current = matches(s, pathname)
          return (
            <li key={s.to} className={`${done ? 'done' : ''} ${current ? 'current' : ''}`}>
              <span className="demo-tick" aria-hidden="true">
                {done ? '✓' : ''}
              </span>
              <div>
                <Link to={s.to}>{s.title}</Link>
                {current ? <p className="small">{s.body}</p> : null}
                {done && !current ? <span className="visually-hidden"> (seen)</span> : null}
              </div>
            </li>
          )
        })}
      </ol>
      <div className="row demo-actions">
        {next && !matches(next, pathname) ? (
          <Link to={next.to} className="btn primary small">
            Next: {next.title}
          </Link>
        ) : null}
        <button
          type="button"
          className="btn small"
          onClick={() => {
            signOut()
            navigate('/login')
          }}
        >
          Switch demo user
        </button>
      </div>
    </aside>
  )
}
