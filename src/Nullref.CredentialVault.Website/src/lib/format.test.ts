import { describe, expect, it } from 'vitest'
import { dateOrNull, expiryPhrase, formatDate, formatDateTime, formatDaysUntil, formatFileSize, fullName, textOrNull } from './format'

describe('format', () => {
  it('formats a date without shifting the day', () => {
    expect(formatDate('2026-10-24')).toBe('24 Oct 2026')
    expect(formatDate('2026-01-01')).toBe('1 Jan 2026')
  })
  it('shows a zoneless date-time (UTC) in the viewer\'s time zone, without naming it', () => {
    const at = new Date(Date.UTC(2026, 9, 24, 9, 5))
    const pad = (n: number) => String(n).padStart(2, '0')
    const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
    const expected = `${at.getDate()} ${months[at.getMonth()]} ${at.getFullYear()}, ${pad(at.getHours())}:${pad(at.getMinutes())}`
    expect(formatDateTime('2026-10-24T09:05:00')).toBe(expected)
    expect(formatDateTime('2026-10-24T09:05:00.123')).toBe(expected)
    expect(formatDateTime('2026-10-24T09:05:00Z')).toBe(expected)
    expect(formatDateTime('2026-10-24T09:05:00')).not.toContain('UTC')
  })
  it('shows the local day for a date-time passed to formatDate', () => {
    const at = new Date(Date.UTC(2026, 9, 24, 23, 30))
    expect(formatDate('2026-10-24T23:30:00')).toBe(`${at.getDate()} ${['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'][at.getMonth()]} ${at.getFullYear()}`)
  })
  it('shows a dash for a missing value', () => {
    expect(formatDate(null)).toBe('\u2014')
    expect(formatDateTime(undefined)).toBe('\u2014')
  })
  it('describes days until expiry from the server count', () => {
    expect(formatDaysUntil(null)).toBe('No expiry')
    expect(formatDaysUntil(0)).toBe('Expires today')
    expect(formatDaysUntil(12)).toBe('In 12 days')
    expect(formatDaysUntil(-3)).toBe('3 days ago')
  })
  it('formats file sizes', () => {
    expect(formatFileSize(512)).toContain('512')
  })
  it('joins names and trims empties', () => {
    expect(fullName('Ada', 'Lovelace')).toBe('Ada Lovelace')
    expect(fullName(null, 'Lovelace')).toBe('Lovelace')
  })
  it('turns blank form fields into null', () => {
    expect(textOrNull('  ')).toBeNull()
    expect(textOrNull(' x ')).toBe('x')
    expect(dateOrNull('')).toBeNull()
    expect(dateOrNull('2026-10-24')).toBe('2026-10-24')
  })
  it('words an expiry in the middle of a sentence', () => {
    expect(expiryPhrase(19)).toBe('expires in 19 days')
    expect(expiryPhrase(0)).toBe('expires today')
    expect(expiryPhrase(-3)).toBe('expired 3 days ago')
    expect(expiryPhrase(null)).toBe('has no expiry')
  })
})
