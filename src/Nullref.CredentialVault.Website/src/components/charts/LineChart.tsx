export interface ChartPoint {
  label: string
  value: number
}

const W = 560
const H = 200
const PAD = { left: 40, right: 12, top: 12, bottom: 28 }

/** A line chart over labelled points, with a baseline of zero and a hidden table so a screen reader gets the figures. */
export function LineChart({ points, title, unit }: { points: readonly ChartPoint[]; title: string; unit: string }) {
  if (points.length === 0) return <div className="empty">No readings yet.</div>
  const max = Math.max(...points.map((p) => p.value), 1)
  const x = (i: number) => PAD.left + (points.length === 1 ? (W - PAD.left - PAD.right) / 2 : (i / (points.length - 1)) * (W - PAD.left - PAD.right))
  const y = (v: number) => PAD.top + (1 - v / max) * (H - PAD.top - PAD.bottom)
  const line = points.map((p, i) => `${x(i).toFixed(1)},${y(p.value).toFixed(1)}`).join(' ')
  const ticks = [0, max / 2, max]
  const step = Math.max(1, Math.ceil(points.length / 6))
  return (
    <figure className="chart">
      <figcaption>{title}</figcaption>
      <svg viewBox={`0 0 ${W} ${H}`} role="img" aria-label={`${title}, ${points.length} readings`}>
        {ticks.map((t) => (
          <g key={t}>
            <line className="grid" x1={PAD.left} x2={W - PAD.right} y1={y(t)} y2={y(t)} />
            <text className="tick" x={PAD.left - 6} y={y(t) + 4} textAnchor="end">
              {Math.round(t * 10) / 10}
            </text>
          </g>
        ))}
        <polyline className="series" points={line} fill="none" />
        {points.map((p, i) => (
          <g key={p.label}>
            <circle className="dot" cx={x(i)} cy={y(p.value)} r={3}>
              <title>{`${p.label}: ${p.value} ${unit}`}</title>
            </circle>
            {i % step === 0 && (
              <text className="tick" x={x(i)} y={H - 8} textAnchor="middle">
                {p.label}
              </text>
            )}
          </g>
        ))}
      </svg>
      <table className="visually-hidden">
        <caption>{title}</caption>
        <tbody>
          {points.map((p) => (
            <tr key={p.label}>
              <th scope="row">{p.label}</th>
              <td>{`${p.value} ${unit}`}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  )
}
