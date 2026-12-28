/**
 * Dates arrive as `YYYY-MM-DD` (LocalDate: a calendar day, shown as is) or `YYYY-MM-DDTHH:mm:ss[.fff]` (LocalDateTime: an
 * instant, UTC by convention, no zone suffix). An instant is shown in the browser's own time zone, without naming it: on
 * screen a time is understood to be the viewer's local time. The zoneless string is parsed by hand as UTC, because
 * `new Date('2026-10-24T09:05:00')` would read it as local time.
 */

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']

interface Parts {
  y: number
  m: number
  d: number
  /** Present when the value carries a time of day, i.e. it is an instant rather than a calendar day. */
  time?: { hh: number; mm: number; ss: number; zone?: string }
}

function parts(value: string): Parts | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2})(?::(\d{2}))?(?:\.\d+)?(Z|[+-]\d{2}:?\d{2})?)?/.exec(value)
  if (!match) return null
  const p: Parts = { y: +match[1], m: +match[2], d: +match[3] }
  if (match[4] !== undefined) p.time = { hh: +match[4], mm: +match[5], ss: +(match[6] ?? 0), zone: match[7] }
  return p
}

/** The instant a value with a time of day stands for. A value with no zone is UTC. */
function instant(p: Parts, value: string): Date {
  const t = p.time!
  return t.zone ? new Date(value) : new Date(Date.UTC(p.y, p.m - 1, p.d, t.hh, t.mm, t.ss))
}

/** `24 Oct 2026`, or an empty-state dash for a missing value. A date-time is shown as the viewer's local day. */
export function formatDate(value: string | null | undefined): string {
  if (!value) return '\u2014'
  const p = parts(value)
  if (!p) return value
  if (!p.time) return `${p.d} ${MONTHS[p.m - 1]} ${p.y}`
  const at = instant(p, value)
  return `${at.getDate()} ${MONTHS[at.getMonth()]} ${at.getFullYear()}`
}

/** `24 Oct 2026, 14:05` in the viewer's time zone (the zone is not named). A plain date has no time to convert. */
export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '\u2014'
  const p = parts(value)
  if (!p) return value
  if (!p.time) return formatDate(value)
  const at = instant(p, value)
  const time = `${String(at.getHours()).padStart(2, '0')}:${String(at.getMinutes()).padStart(2, '0')}`
  return `${at.getDate()} ${MONTHS[at.getMonth()]} ${at.getFullYear()}, ${time}`
}

/** "in 12 days", "today", "3 days ago". Takes the server's own count so the browser clock never decides. */
export function formatDaysUntil(days: number | null | undefined): string {
  if (days === null || days === undefined) return 'No expiry'
  if (days === 0) return 'Expires today'
  if (days === 1) return 'Expires tomorrow'
  if (days === -1) return 'Expired yesterday'
  return days > 0 ? `In ${days} days` : `${-days} days ago`
}

/** Mid-sentence form of the above: "expires in 19 days", "expired 3 days ago". */
export function expiryPhrase(days: number | null | undefined): string {
  if (days === null || days === undefined) return 'has no expiry'
  if (days === 0) return 'expires today'
  if (days === 1) return 'expires tomorrow'
  if (days === -1) return 'expired yesterday'
  return days > 0 ? `expires in ${days} days` : `expired ${-days} days ago`
}

export function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

/** `Dana Whitaker`; the API sends first and last separately. */
export function fullName(first: string | null | undefined, last: string | null | undefined): string {
  return [first, last].filter(Boolean).join(' ')
}

/** "Texas licence TX-12345" style one-liner for lists. */
export function credentialLabel(c: {
  type: string
  subType?: string | null
  issuingState?: string | null
  number?: string | null
}): string {
  const parts = [c.subType ? `${typeLabel(c.type)} ${c.subType}` : typeLabel(c.type)]
  if (c.issuingState) parts.push(c.issuingState)
  if (c.number) parts.push(c.number)
  return parts.join(' \u00b7 ')
}

const TYPE_LABELS: Record<string, string> = {
  StateLicense: 'State license',
  BoardCertification: 'Board certification',
  DeaRegistration: 'DEA registration',
  LifeSupportCertificate: 'Life-support certificate',
  ExclusionStatus: 'Exclusion status',
  Reference: 'Reference',
  SupportingDocument: 'Supporting document',
  Immunization: 'Immunization',
  TbTest: 'TB test',
  DrugScreen: 'Drug screen',
  BackgroundCheck: 'Background check',
  FitTest: 'Mask fit test',
  PhysicalExam: 'Physical exam',
  SkillsChecklist: 'Skills checklist',
  CompetencyAttestation: 'Competency attestation',
  ContinuingEducation: 'Continuing education',
}

/** Whether a profession is a nurse, so a license can be checked through Nursys. Mirrors the server's rule. */
export function isNurseProfession(profession: string | null | undefined): boolean {
  const text = (profession ?? '').trim().toLowerCase()
  return /nurse|practitioner|aprn|anesthetist|midwife|practical|vocational/.test(text) || ['rn', 'lpn', 'lvn'].includes(text)
}

export function typeLabel(type: string): string {
  return TYPE_LABELS[type] ?? type
}

/** `LocalDate` for an `<input type="date">` value; empty string means "no date" and goes to the API as null. */
export function dateOrNull(value: string): string | null {
  return value.trim() === '' ? null : value
}

export function textOrNull(value: string): string | null {
  const trimmed = value.trim()
  return trimmed === '' ? null : trimmed
}
