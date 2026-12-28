import { useEffect, useId, useRef, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ApiError } from '../lib/api'
import { Skeleton } from './Skeleton'

/** A failed request, shown plainly. Never substitutes stub data for the failure (standard section 26). */
export function ErrorNotice({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const message = error instanceof ApiError || error instanceof Error ? error.message : 'Something went wrong.'
  // A validation failure is already shown beside the fields it is about; repeating it in a banner makes a screen reader say it twice.
  if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0 && !onRetry) return null
  return (
    <div className="notice error" role="alert">
      <div>{message}</div>
      {onRetry && (
        <button type="button" className="linklike" onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  )
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="empty">{children}</div>
}

export function PageHead({ title, subtitle, actions }: { title: string; subtitle?: ReactNode; actions?: ReactNode }) {
  return (
    <div className="page-head">
      <div>
        <h1>{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {actions && <div className="row">{actions}</div>}
    </div>
  )
}

/** A labelled form control with its hint and any field error from the API wired up for screen readers. */
export function Field({
  label,
  hint,
  error,
  children,
}: {
  label: string
  hint?: string
  error?: string
  children: (props: { id: string; 'aria-describedby'?: string; 'aria-invalid'?: boolean }) => ReactNode
}) {
  const id = useId()
  const describedBy = [hint ? `${id}-hint` : '', error ? `${id}-error` : ''].filter(Boolean).join(' ') || undefined
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children({ id, 'aria-describedby': describedBy, 'aria-invalid': error ? true : undefined })}
      {hint && (
        <span className="hint" id={`${id}-hint`}>
          {hint}
        </span>
      )}
      {error && (
        <span className="error" id={`${id}-error`}>
          {error}
        </span>
      )}
    </div>
  )
}

/**
 * Lets a submit handler start once until the request settles. A fast double click fires twice before React re-renders the
 * disabled button, so `isPending` alone cannot stop the second request.
 */
export function useSubmitOnce() {
  const busy = useRef(false)
  return (start: (done: () => void) => void) => {
    if (busy.current) return
    busy.current = true
    start(() => {
      busy.current = false
    })
  }
}

/** First error the API reported for a field, matched case-insensitively (the API spells fields in PascalCase). */
export function fieldError(error: unknown, field: string): string | undefined {
  if (!(error instanceof ApiError)) return undefined
  const key = Object.keys(error.fieldErrors).find((k) => k.toLowerCase() === field.toLowerCase())
  return key ? error.fieldErrors[key][0] : undefined
}

/**
 * A modal dialog. Focus moves into it on open and Escape closes it. Irreversible actions use `ConfirmDialog`, which states
 * the real consequence (standard section 26).
 */
export function Dialog({
  title,
  onClose,
  children,
  wide,
}: {
  title: string
  onClose: () => void
  children: ReactNode
  wide?: boolean
}) {
  const titleId = useId()
  const ref = useRef<HTMLDivElement>(null)
  // Callers pass a new onClose on every render. Keep the latest in a ref so the effect below runs once, on open, and does
  // not pull focus out of the field being typed in each time the parent re-renders.
  const closeRef = useRef(onClose)
  useEffect(() => {
    closeRef.current = onClose
  })
  // Set once anything inside has been edited, so a stray click outside cannot throw the typing away.
  const dirty = useRef(false)

  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null
    ref.current?.focus()
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        closeRef.current()
        return
      }
      if (event.key !== 'Tab' || !ref.current) return
      // Keep Tab and Shift+Tab inside the dialog.
      const focusable = Array.from(
        ref.current.querySelectorAll<HTMLElement>('a[href], button, input, select, textarea, [tabindex]:not([tabindex="-1"])'),
      ).filter((el) => !(el as HTMLButtonElement).disabled && el.getClientRects().length > 0)
      if (focusable.length === 0) {
        event.preventDefault()
        ref.current.focus()
        return
      }
      const first = focusable[0]
      const last = focusable[focusable.length - 1]
      const active = document.activeElement
      if (!ref.current.contains(active) || active === ref.current) {
        event.preventDefault()
        ;(event.shiftKey ? last : first).focus()
      } else if (event.shiftKey && active === first) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && active === last) {
        event.preventDefault()
        first.focus()
      }
    }
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('keydown', onKey)
      previous?.focus?.()
    }
  }, [])

  return (
    <div className="overlay" onMouseDown={(e) => e.target === e.currentTarget && !dirty.current && onClose()}>
      <div
        className={`dialog${wide ? ' wide' : ''}`}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        tabIndex={-1}
        ref={ref}
        onInput={() => {
          dirty.current = true
        }}
        onChange={() => {
          dirty.current = true
        }}
      >
        <div className="dialog-head">
          <h2 id={titleId}>{title}</h2>
        </div>
        <div className="dialog-body">{children}</div>
      </div>
    </div>
  )
}

export function ConfirmDialog({
  title,
  consequence,
  confirmLabel,
  busy,
  error,
  onConfirm,
  onClose,
}: {
  title: string
  /** What will actually happen, in plain words. */
  consequence: ReactNode
  confirmLabel: string
  busy?: boolean
  error?: unknown
  onConfirm: () => void
  onClose: () => void
}) {
  return (
    <Dialog title={title} onClose={onClose}>
      <p>{consequence}</p>
      {error ? <ErrorNotice error={error} /> : null}
      <div className="dialog-actions">
        <button type="button" className="btn" onClick={onClose} disabled={busy}>
          Cancel
        </button>
        <button type="button" className="btn danger" onClick={onConfirm} disabled={busy}>
          {busy ? 'Working\u2026' : confirmLabel}
        </button>
      </div>
    </Dialog>
  )
}

export function Pager({
  page,
  totalPages,
  onPage,
}: {
  page: number
  totalPages: number
  onPage: (page: number) => void
}) {
  if (totalPages <= 1) return null
  return (
    <nav className="pager" aria-label="Pagination">
      <button type="button" className="btn small" disabled={page <= 1} onClick={() => onPage(Math.min(page - 1, totalPages))}>
        Previous
      </button>
      <span className="muted small">
        Page {page} of {totalPages}
      </span>
      <button type="button" className="btn small" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>
        Next
      </button>
    </nav>
  )
}

export function Tile({
  to,
  value,
  label,
  tone,
  loading,
}: {
  to?: string
  value: ReactNode
  label: string
  tone?: 'bad' | 'warn'
  /** Show a shimmer where the figure will be, instead of a placeholder character. */
  loading?: boolean
}) {
  const inner = (
    <>
      <div className={tone ? `value tone-text-${tone}` : 'value'}>
        {loading ? (
          <>
            <Skeleton w="3.6rem" h="2.2rem" className="sk-figure" />
            <span className="visually-hidden">Loading</span>
          </>
        ) : (
          value
        )}
      </div>
      <div className="label">{label}</div>
    </>
  )
  return to ? (
    <Link className="card tile" to={to}>
      {inner}
    </Link>
  ) : (
    <div className="card tile">{inner}</div>
  )
}
