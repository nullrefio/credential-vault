export interface Bar {
  label: string
  value: number
  /** When given, the bar is drawn against this total (a share), and the figure reads "value of total". */
  total?: number
}

/** Horizontal bars, one per row, with the figure beside each. Plain markup: it needs no axes and reads in a screen reader as a list. */
export function BarChart({ bars, title, unit }: { bars: readonly Bar[]; title: string; unit?: string }) {
  if (bars.length === 0) return <div className="empty">Nothing to show yet.</div>
  const max = Math.max(...bars.map((b) => b.total ?? b.value), 1)
  return (
    <figure className="chart">
      <figcaption>{title}</figcaption>
      <ul className="bars">
        {bars.map((b) => (
          <li key={b.label}>
            <span className="bar-label">{b.label}</span>
            <span className="bar-track" aria-hidden="true">
              <span className="bar-fill" style={{ width: `${(b.value / max) * 100}%` }} />
            </span>
            <span className="bar-figure">{b.total === undefined ? `${b.value}${unit ? ` ${unit}` : ''}` : `${b.value} of ${b.total}`}</span>
          </li>
        ))}
      </ul>
    </figure>
  )
}
