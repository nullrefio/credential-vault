import type {
  AlertType,
  AssignmentStatus,
  GapKind,
  ReadinessStatus,
  MessageChannel,
  MessageKind,
  MessageStatus,
  CredentialStatus,
  CredentialType,
  ExclusionOutcome,
  HealthResult,
  ScreeningStatus,
  ReferenceStatus,
  VerificationSource,
  VerificationStatus,
} from './types'

/** The tone drives colour (CSS `--tone-*` tokens); the glyph and the label mean the badge never relies on colour alone. */
export type Tone = 'good' | 'warn' | 'bad' | 'neutral' | 'info'

export interface StatusDisplay {
  label: string
  tone: Tone
  glyph: string
}

export const CREDENTIAL_STATUS: Record<CredentialStatus, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Verified: { label: 'Verified', tone: 'good', glyph: '\u2713' },
  Expiring: { label: 'Expiring', tone: 'warn', glyph: '!' },
  Expired: { label: 'Expired', tone: 'bad', glyph: '\u2715' },
  Flagged: { label: 'Flagged', tone: 'bad', glyph: '\u2691' },
  Rejected: { label: 'Rejected', tone: 'bad', glyph: '\u2715' },
  Unverified: { label: 'Unverified', tone: 'neutral', glyph: '\u25cb' },
}

export const VERIFICATION_STATUS: Record<VerificationStatus, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Verified: { label: 'Verified', tone: 'good', glyph: '\u2713' },
  Pending: { label: 'Pending', tone: 'info', glyph: '\u2026' },
  Failed: { label: 'Failed', tone: 'bad', glyph: '\u2715' },
  Discrepancy: { label: 'Discrepancy', tone: 'bad', glyph: '\u2691' },
  NotFoundInSource: { label: 'Not found in source', tone: 'warn', glyph: '?' },
}

export const EXCLUSION_OUTCOME: Record<ExclusionOutcome, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Clear: { label: 'Clear', tone: 'good', glyph: '\u2713' },
  Listed: { label: 'Listed', tone: 'bad', glyph: '\u2715' },
  ManualReviewNeeded: { label: 'Manual review needed', tone: 'warn', glyph: '!' },
}

export const REFERENCE_STATUS: Record<ReferenceStatus, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Requested: { label: 'Requested', tone: 'info', glyph: '\u2026' },
  Received: { label: 'Received', tone: 'warn', glyph: '!' },
  Verified: { label: 'Verified', tone: 'good', glyph: '\u2713' },
  Declined: { label: 'Declined', tone: 'neutral', glyph: '\u2715' },
  Expired: { label: 'Expired', tone: 'neutral', glyph: '\u25cb' },
}

export const ALERT_TYPE: Record<AlertType, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Expiring90Days: { label: 'Expires in 90 days', tone: 'info', glyph: '!' },
  Expiring60Days: { label: 'Expires in 60 days', tone: 'info', glyph: '!' },
  Expiring30Days: { label: 'Expires in 30 days', tone: 'warn', glyph: '!' },
  Expiring7Days: { label: 'Expires in 7 days', tone: 'bad', glyph: '!' },
  Expired: { label: 'Expired', tone: 'bad', glyph: '\u2715' },
  Discrepancy: { label: 'Discrepancy', tone: 'bad', glyph: '\u2691' },
  ExclusionHit: { label: 'Exclusion hit', tone: 'bad', glyph: '\u2715' },
  LicenseStatusChanged: { label: 'License status changed', tone: 'warn', glyph: '!' },
  MedicareRevoked: { label: 'Medicare revoked', tone: 'bad', glyph: '\u2715' },
  ExpiresBeforeAssignmentEnd: { label: 'Expires before assignment ends', tone: 'warn', glyph: '!' },
  AssignmentNotReady: { label: 'Assignment not ready', tone: 'bad', glyph: '!' },
  NursysDiscipline: { label: 'Nursys discipline', tone: 'bad', glyph: '\u2691' },
  ScreeningAdverse: { label: 'Screening needs review', tone: 'bad', glyph: '\u2691' },
  MessageFailed: { label: 'Message not delivered', tone: 'warn', glyph: '\u2715' },
}

const SOURCE_LABELS: Record<VerificationSource, string> = {
  Unknown: 'Unknown',
  Manual: 'Checked by a person',
  NpiDataStateBoard: 'State board data (NpiData)',
  NpiDataExclusion: 'Exclusion lists (NpiData)',
  NpiDataNppes: 'NPPES (NpiData)',
  Nursys: 'Nursys',
  Npdb: 'NPDB',
  Fsmb: 'FSMB',
  Abms: 'ABMS',
  DeaNtis: 'DEA',
  ScreeningVendor: 'Screening vendor',
  ClinicianAttestation: 'Clinician attestation',
  DocumentExtraction: 'Read from a document',
}

export function sourceLabel(source: VerificationSource | null | undefined): string {
  return source ? SOURCE_LABELS[source] : '\u2014'
}

/** Types a manual verification and a packet may reference; an exclusion status is checked through the exclusion lists. */
export const CREDENTIAL_TYPES = [
  'StateLicense',
  'BoardCertification',
  'DeaRegistration',
  'LifeSupportCertificate',
  'SupportingDocument',
  'Immunization',
  'TbTest',
  'DrugScreen',
  'BackgroundCheck',
  'FitTest',
  'PhysicalExam',
  'SkillsChecklist',
  'CompetencyAttestation',
  'ContinuingEducation',
] as const

/** Suggestions for the sub-type box: a life-support card is ACLS or BLS, and an immunization names its vaccine. The field takes any text. */
export const SUB_TYPE_SUGGESTIONS = ['ACLS', 'BLS', 'PALS', 'NRP', 'TNCC', 'Hepatitis B', 'MMR', 'Varicella', 'Influenza', 'Tdap', 'COVID-19'] as const

/** Statuses a recipient may rely on. The packet endpoint accepts only these. */
export const SHAREABLE: readonly CredentialStatus[] = ['Verified', 'Expiring']

/** What the manual verification form offers. `Pending` is set by the system, not chosen. */
export const MANUAL_OUTCOMES: readonly VerificationStatus[] = ['Verified', 'Failed', 'Discrepancy', 'NotFoundInSource']

export const MESSAGE_STATUS: Record<MessageStatus, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Queued: { label: 'Queued', tone: 'info', glyph: '\u2026' },
  Sent: { label: 'Sent', tone: 'info', glyph: '\u2192' },
  Delivered: { label: 'Delivered', tone: 'good', glyph: '\u2713' },
  Failed: { label: 'Failed', tone: 'bad', glyph: '\u2715' },
  Bounced: { label: 'Bounced', tone: 'bad', glyph: '\u2715' },
  OptedOut: { label: 'Opted out', tone: 'neutral', glyph: '\u25cb' },
}

export const MESSAGE_CHANNEL: Record<MessageChannel, string> = { Unknown: 'Unknown', Email: 'Email', Sms: 'Text' }

export const MESSAGE_KIND: Record<MessageKind, string> = {
  Unknown: 'Unknown',
  PasswordReset: 'Password reset',
  ReferenceRequest: 'Reference request',
  StaffAlert: 'Staff alert',
  RenewalReminder: 'Renewal reminder',
  MissingItemsRequest: 'Missing items',
  ChecklistRequest: 'Checklist request',
  AttestationRequest: 'Attestation request',
  ScreeningInvite: 'Screening invite',
  PacketLink: 'Packet link',
  Custom: 'Message',
}

/** What staff may pick when composing a one-off from a template. Other templates are sent from their own screens. */
export const COMPOSE_STATUS_FILTERS: readonly MessageStatus[] = ['Queued', 'Sent', 'Delivered', 'Failed', 'Bounced', 'OptedOut']

export const READINESS_STATUS: Record<ReadinessStatus, StatusDisplay> = {
  Unknown: { label: 'Not checked', tone: 'neutral', glyph: '?' },
  Ready: { label: 'Ready', tone: 'good', glyph: '\u2713' },
  AtRisk: { label: 'At risk', tone: 'warn', glyph: '!' },
  NotReady: { label: 'Not ready', tone: 'bad', glyph: '\u2715' },
}

export const ASSIGNMENT_STATUS: Record<AssignmentStatus, string> = {
  Unknown: 'Unknown',
  Pending: 'Pending',
  Submitted: 'Submitted',
  Confirmed: 'Confirmed',
  Active: 'Active',
  Completed: 'Completed',
  Cancelled: 'Cancelled',
}

export const GAP_KIND: Record<GapKind, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Missing: { label: 'Missing', tone: 'bad', glyph: '\u2715' },
  Unverified: { label: 'Not verified', tone: 'warn', glyph: '\u25cb' },
  ExpiresBeforeEnd: { label: 'Expires before the end', tone: 'warn', glyph: '!' },
  Expired: { label: 'Expired', tone: 'bad', glyph: '\u2715' },
  Flagged: { label: 'Flagged', tone: 'bad', glyph: '\u2691' },
}

/** Statuses an assignment can still change from; the rest are final. */
export const OPEN_ASSIGNMENT_STATUSES: readonly AssignmentStatus[] = ['Pending', 'Submitted', 'Confirmed', 'Active']

/** The types the Health & screening tab shows, in the order it groups them, with the heading for each. */
export const HEALTH_GROUPS: readonly { type: CredentialType; heading: string }[] = [
  { type: 'Immunization', heading: 'Immunizations' },
  { type: 'TbTest', heading: 'TB tests' },
  { type: 'DrugScreen', heading: 'Drug screen' },
  { type: 'BackgroundCheck', heading: 'Background check' },
  { type: 'FitTest', heading: 'Fit test' },
  { type: 'PhysicalExam', heading: 'Physical exam' },
]

export const HEALTH_TYPES: readonly CredentialType[] = HEALTH_GROUPS.map((g) => g.type)

export const HEALTH_RESULT_LABELS: Record<HealthResult, string> = {
  Unknown: 'No result',
  Positive: 'Positive',
  Negative: 'Negative',
  Clear: 'Clear',
  Consider: 'Consider',
  Adverse: 'Adverse',
  DeclinedWithExemption: 'Declined (exemption)',
}

/** The results a person may record for each type of item. */
export const RESULTS_FOR_TYPE: Partial<Record<CredentialType, readonly HealthResult[]>> = {
  Immunization: ['Positive', 'Negative', 'DeclinedWithExemption'],
  TbTest: ['Negative', 'Positive', 'Clear'],
  DrugScreen: ['Negative', 'Positive'],
  BackgroundCheck: ['Clear', 'Consider', 'Adverse'],
  FitTest: ['Clear', 'Adverse'],
  PhysicalExam: ['Clear', 'Adverse'],
}

/** A result that needs a person's attention reads as a warning, never as a pass. */
export const HEALTH_RESULT_TONE: Record<HealthResult, Tone> = {
  Unknown: 'neutral',
  Positive: 'info',
  Negative: 'info',
  Clear: 'good',
  Consider: 'bad',
  Adverse: 'bad',
  DeclinedWithExemption: 'warn',
}

/** The four steps a screening order moves through, in order. */
export const SCREENING_STEPS: readonly { status: ScreeningStatus; label: string }[] = [
  { status: 'Ordered', label: 'Ordered' },
  { status: 'Invited', label: 'Invited' },
  { status: 'InProgress', label: 'In progress' },
  { status: 'Complete', label: 'Complete' },
]

export const CHECKLIST_STATUS: Record<string, StatusDisplay> = {
  Sent: { label: 'Waiting for the clinician', tone: 'info', glyph: '\u25CB' },
  InProgress: { label: 'In progress', tone: 'info', glyph: '\u25D0' },
  Submitted: { label: 'Ready to review', tone: 'warn', glyph: '!' },
  Reviewed: { label: 'On file', tone: 'good', glyph: '\u2713' },
  Cancelled: { label: 'Cancelled', tone: 'neutral', glyph: '\u2013' },
}

export const ATTESTATION_STANDING: Record<string, StatusDisplay> = {
  NotSigned: { label: 'Not signed', tone: 'warn', glyph: '!' },
  Signed: { label: 'Signed', tone: 'good', glyph: '\u2713' },
  Due: { label: 'Due to sign again', tone: 'warn', glyph: '!' },
}

export const RATING_LABELS = ['', 'No experience', 'Limited', 'Competent', 'Proficient'] as const
export const FREQUENCIES = ['', 'Daily', 'Weekly', 'Monthly', 'Rarely'] as const

export const VMS_STATUS: Record<string, StatusDisplay> = {
  Unknown: { label: 'Unknown', tone: 'neutral', glyph: '?' },
  Submitted: { label: 'Submitted', tone: 'info', glyph: '\u2192' },
  Accepted: { label: 'Accepted', tone: 'good', glyph: '\u2713' },
  NeedsInfo: { label: 'Needs info', tone: 'warn', glyph: '!' },
  Rejected: { label: 'Rejected', tone: 'bad', glyph: '\u2715' },
  NotSent: { label: 'Not sent', tone: 'bad', glyph: '\u2715' },
}
