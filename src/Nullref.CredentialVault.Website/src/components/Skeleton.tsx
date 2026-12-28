import { createContext, useContext, type CSSProperties, type ReactNode } from 'react'
import './skeleton.css'

/**
 * The skeleton framework. Build a loading state from the page it stands in for:
 *
 *   `SkeletonRegion`  wraps a loading state once: one polite "Loading" announcement, the shimmer hidden from screen readers.
 *                     Nested regions collapse into the outer one, so shapes compose freely.
 *   `Skeleton`        one shimmering block (a line of text, a pill, a button, an avatar).
 *   `SkeletonTable`   a real table header with shimmering rows, from a column spec.
 *   `SkeletonList`    a `plain-list` of rows (optionally with a badge and an action button).
 *   `SkeletonFieldset`, `SkeletonText`  a checkbox group and a paragraph.
 *
 * Keep real, static text (headings, column headers, tab names) and shimmer only what the API supplies. Page-sized
 * compositions are in `PageSkeletons.tsx`.
 */

const InRegion = createContext(false)

export function SkeletonRegion({
  label = 'Loading',
  className,
  children,
}: {
  label?: string
  className?: string
  children: ReactNode
}) {
  const nested = useContext(InRegion)
  if (nested) return <div className={className}>{children}</div>
  return (
    <InRegion.Provider value>
      <div
        className={className ? `sk-region ${className}` : 'sk-region'}
        role="status"
        aria-live="polite"
        aria-busy="true"
      >
        <span className="visually-hidden">{label}</span>
        <div aria-hidden="true">{children}</div>
      </div>
    </InRegion.Provider>
  )
}

type Size = string | number

const size = (value: Size | undefined) => (typeof value === 'number' ? `${value}px` : value)

export interface SkeletonProps {
  /** Width: a number is pixels, a string is any CSS length. Defaults to the full width of the parent. */
  w?: Size
  /** Height. Defaults to one line of text. */
  h?: Size
  /** A pill (badges, chips). */
  round?: boolean
  /** A circle (avatars, the seal). Give `w` and `h` the same value. */
  circle?: boolean
  /** A button-shaped block. */
  button?: boolean
  /** A smaller line, for the muted second line of a cell. */
  small?: boolean
  /** Sit in a line of text or a flex row beside other things instead of filling the row. */
  inline?: boolean
  className?: string
}

export function Skeleton({ w, h, round, circle, button, small, inline, className }: SkeletonProps) {
  const classes = [
    'sk',
    round && 'round',
    circle && 'circle',
    button && 'sk-btn',
    small && 'sk-small',
    inline && 'inline',
    className,
  ]
    .filter(Boolean)
    .join(' ')
  const style: CSSProperties = { width: size(w), height: size(h) }
  // A block with a fixed size (a checkbox, an avatar, a button) must not be squeezed by a flex row; a percentage may shrink.
  if (w !== undefined && !(typeof w === 'string' && w.includes('%'))) style.flexShrink = 0
  return <span className={classes} style={style} />
}

// Line widths cycle through a fixed set, so rows look like content without anything random (and every screenshot matches).
const LINE = ['72%', '58%', '84%', '64%', '78%', '52%', '68%', '88%']
const SUB = ['48%', '62%', '40%', '55%']
const pick = (set: string[], row: number, offset = 0) => set[(row + offset) % set.length]

export function SkeletonText({ lines = 3, label }: { lines?: number; label?: string }) {
  return (
    <SkeletonRegion label={label}>
      {Array.from({ length: lines }, (_, i) => (
        <div className="sk-cell" key={i}>
          <Skeleton w={i === lines - 1 && lines > 1 ? '60%' : pick(LINE, i, 2)} />
        </div>
      ))}
    </SkeletonRegion>
  )
}

/** What a cell holds, so the shimmer has the same shape as the value it stands in for. */
export type SkeletonCell =
  'text' | 'two-line' | 'mono' | 'date' | 'badge' | 'short' | 'actions' | 'actions-2'

export interface SkeletonColumn {
  /** The real column header. Omit for a shimmering header, or pass '' for none (an actions column). */
  header?: string
  cell?: SkeletonCell
}

function CellShape({ kind, row, col }: { kind: SkeletonCell; row: number; col: number }) {
  switch (kind) {
    case 'two-line':
      return (
        <>
          <div className="sk-cell">
            <Skeleton w={pick(LINE, row, col)} />
          </div>
          <div className="sk-cell small">
            <Skeleton small w={pick(SUB, row, col)} />
          </div>
        </>
      )
    case 'date':
      return (
        <>
          <div className="sk-cell">
            <Skeleton w="6rem" />
          </div>
          <div className="sk-cell small">
            <Skeleton small w="3.8rem" />
          </div>
        </>
      )
    case 'mono':
      return (
        <div className="sk-cell">
          <Skeleton w={row % 2 ? '5.5rem' : '6.5rem'} />
        </div>
      )
    case 'badge':
      return (
        <div className="sk-cell">
          <Skeleton round h="1.3rem" w={row % 3 === 1 ? '4.6rem' : '5.6rem'} />
        </div>
      )
    case 'short':
      return (
        <div className="sk-cell">
          <Skeleton w="2.2rem" />
        </div>
      )
    case 'actions':
      return (
        <div className="sk-actions">
          <Skeleton button w="4.2rem" />
        </div>
      )
    case 'actions-2':
      return (
        <div className="sk-actions">
          <Skeleton button w="4.2rem" />
          <Skeleton button w="3.6rem" />
        </div>
      )
    default:
      return (
        <div className="sk-cell">
          <Skeleton w={pick(LINE, row, col)} />
        </div>
      )
  }
}

/** A table with its real header and shimmering rows. Rows are as tall as real ones, so the page does not jump. */
export function SkeletonTable({
  columns,
  rows = 6,
  label,
}: {
  columns: SkeletonColumn[]
  rows?: number
  label?: string
}) {
  return (
    <SkeletonRegion label={label}>
      <div className="table-wrap sk-table">
        <table className="data">
          <thead>
            <tr>
              {columns.map((c, i) => (
                <th key={i} scope="col">
                  {c.header === undefined ? <Skeleton h="0.75rem" w="4.5rem" /> : c.header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {Array.from({ length: rows }, (_, row) => (
              <tr key={row}>
                {columns.map((c, col) => (
                  <td key={col} className={c.cell?.startsWith('actions') ? 'actions' : undefined}>
                    <CellShape kind={c.cell ?? 'text'} row={row} col={col} />
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </SkeletonRegion>
  )
}

/** A `plain-list` of rows: an optional status badge and name, a muted second line, and an optional action button. */
export function SkeletonList({
  rows = 4,
  badge,
  secondLine = true,
  action,
  label,
}: {
  rows?: number
  badge?: boolean
  secondLine?: boolean
  action?: boolean
  label?: string
}) {
  return (
    <SkeletonRegion label={label}>
      <ul className="plain-list sk-list">
        {Array.from({ length: rows }, (_, row) => (
          <li key={row} className="row between" style={{ flexWrap: 'nowrap' }}>
            <div className="sk-stack">
              <div className="sk-cell">
                {badge && <Skeleton round h="1.3rem" w={row % 3 === 1 ? '4.6rem' : '5.8rem'} />}
                <Skeleton
                  w={pick(
                    ['min(14rem, 62%)', 'min(10rem, 48%)', 'min(12rem, 55%)', 'min(9rem, 42%)'],
                    row,
                  )}
                />
              </div>
              {secondLine && (
                <div className="sk-cell small">
                  <Skeleton small w={pick(['70%', '55%', '64%', '48%'], row)} />
                </div>
              )}
            </div>
            {action && <Skeleton button w="6.2rem" />}
          </li>
        ))}
      </ul>
    </SkeletonRegion>
  )
}

/** A group of checkbox rows (the credentials to put in a packet), each with a name and a status badge. */
export function SkeletonFieldset({
  legend,
  rows = 3,
  label,
}: {
  legend?: string
  rows?: number
  label?: string
}) {
  return (
    <SkeletonRegion label={label}>
      <fieldset className="sk-fieldset">
        {legend && <legend>{legend}</legend>}
        {Array.from({ length: rows }, (_, row) => (
          <div className="row" key={row}>
            <Skeleton w="1rem" h="1rem" />
            <div className="sk-stack">
              <Skeleton w={pick(['70%', '58%', '64%'], row)} />
            </div>
            <Skeleton round h="1.3rem" w="5.4rem" />
          </div>
        ))}
      </fieldset>
    </SkeletonRegion>
  )
}

/** A labelled input: the label bar over a field-sized block. */
export function SkeletonField({
  label: labelWidth = '7rem',
  tall,
}: {
  label?: string
  tall?: boolean
}) {
  return (
    <div className="sk-field">
      <Skeleton small w={labelWidth} />
      <Skeleton className={tall ? 'sk-textarea' : 'sk-input'} />
    </div>
  )
}
