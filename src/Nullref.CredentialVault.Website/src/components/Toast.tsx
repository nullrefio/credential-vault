import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'

interface ToastItem {
  id: number
  lines: string[]
}

const ToastContext = createContext<(lines: string | string[]) => void>(() => {})

/** Shows a short confirmation (for example what was sent and to whom). Lives in a polite live region, so it is also read out. */
export function useToast() {
  return useContext(ToastContext)
}

const SHOW_MS = 6000

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([])
  const next = useRef(1)
  const timers = useRef<number[]>([])

  const show = useCallback((lines: string | string[]) => {
    const id = next.current++
    setItems((current) => [...current, { id, lines: Array.isArray(lines) ? lines : [lines] }])
    timers.current.push(window.setTimeout(() => setItems((current) => current.filter((t) => t.id !== id)), SHOW_MS))
  }, [])

  useEffect(() => () => timers.current.forEach((t) => window.clearTimeout(t)), [])
  const value = useMemo(() => show, [show])

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div className="toasts" aria-live="polite">
        {items.map((t) => (
          <div className="toast" key={t.id}>
            {t.lines.map((line) => (
              <div key={line}>{line}</div>
            ))}
            <button type="button" className="toast-close" aria-label="Dismiss" onClick={() => setItems((c) => c.filter((x) => x.id !== t.id))}>
              &times;
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
