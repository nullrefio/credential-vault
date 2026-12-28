import { forwardRef, useEffect, useImperativeHandle, useRef, useState, type ReactNode } from 'react'
import { Dialog, ErrorNotice, Field, fieldError } from '../ui'

export interface SignatureValue {
  typedName: string
  drawnSignaturePng: string | null
}

/**
 * Where a clinician signs: a typed full name (the signature itself), an optional drawn mark, and the words they agree to, shown
 * next to the button. The server stores who, what was shown, when and a hash; this dialog only collects the name and the mark.
 */
export function SignDialog(props: {
  title: string
  /** What is being signed, shown above the signature. */
  children?: ReactNode
  consentText: string
  confirmLabel?: string
  initialName?: string
  busy?: boolean
  error?: unknown
  onSign: (value: SignatureValue) => void
  onClose: () => void
}) {
  const [name, setName] = useState(props.initialName ?? '')
  const [agreed, setAgreed] = useState(false)
  const pad = useRef<SignaturePadHandle>(null)

  return (
    <Dialog title={props.title} onClose={props.onClose} wide>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          props.onSign({ typedName: name.trim(), drawnSignaturePng: pad.current?.toPng() ?? null })
        }}
      >
        {props.children}
        <Field label="Type your full name to sign" error={fieldError(props.error, 'typedName')}>
          {(f) => (
            <input
              {...f}
              type="text"
              value={name}
              maxLength={150}
              autoComplete="name"
              onChange={(e) => setName(e.target.value)}
            />
          )}
        </Field>
        <SignaturePad ref={pad} />
        <label className="row">
          <input type="checkbox" checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />
          <span>{props.consentText}</span>
        </label>
        {props.error ? <ErrorNotice error={props.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={props.onClose} disabled={props.busy}>
            Cancel
          </button>
          <button
            type="submit"
            className="btn primary"
            disabled={props.busy || !agreed || name.trim().length < 2}
          >
            {props.busy ? 'Signing…' : (props.confirmLabel ?? 'Sign')}
          </button>
        </div>
      </form>
    </Dialog>
  )
}

export interface SignaturePadHandle {
  /** The drawn mark as base64 PNG, or null when nothing was drawn. */
  toPng: () => string | null
}

/** An optional drawing area. Pointer events cover mouse, touch and pen; leaving it blank is fine, the typed name is the signature. */
export const SignaturePad = forwardRef<SignaturePadHandle>(function SignaturePad(_props, ref) {
  const canvas = useRef<HTMLCanvasElement>(null)
  const drawing = useRef(false)
  const [drawn, setDrawn] = useState(false)

  useImperativeHandle(ref, () => ({
    toPng: () => {
      const el = canvas.current
      if (!el || !drawn) return null
      return el.toDataURL('image/png').replace(/^data:image\/png;base64,/, '')
    },
  }))

  useEffect(() => {
    const el = canvas.current
    const context = el?.getContext('2d')
    if (!el || !context) return
    context.lineWidth = 2
    context.lineCap = 'round'
    context.strokeStyle = '#111'
  }, [])

  const point = (event: React.PointerEvent<HTMLCanvasElement>) => {
    const rect = event.currentTarget.getBoundingClientRect()
    return {
      x: ((event.clientX - rect.left) / rect.width) * event.currentTarget.width,
      y: ((event.clientY - rect.top) / rect.height) * event.currentTarget.height,
    }
  }

  return (
    <div className="signature-pad">
      <p className="muted small" id="pad-hint">
        Optional: draw your signature with a mouse, finger or pen.
      </p>
      <canvas
        ref={canvas}
        width={480}
        height={140}
        aria-label="Signature drawing area"
        aria-describedby="pad-hint"
        onPointerDown={(e) => {
          const context = canvas.current?.getContext('2d')
          if (!context) return
          e.currentTarget.setPointerCapture(e.pointerId)
          drawing.current = true
          const p = point(e)
          context.beginPath()
          context.moveTo(p.x, p.y)
        }}
        onPointerMove={(e) => {
          if (!drawing.current) return
          const context = canvas.current?.getContext('2d')
          if (!context) return
          const p = point(e)
          context.lineTo(p.x, p.y)
          context.stroke()
          setDrawn(true)
        }}
        onPointerUp={() => {
          drawing.current = false
        }}
      />
      <button
        type="button"
        className="btn small"
        onClick={() => {
          const el = canvas.current
          el?.getContext('2d')?.clearRect(0, 0, el.width, el.height)
          setDrawn(false)
        }}
      >
        Clear drawing
      </button>
    </div>
  )
})
