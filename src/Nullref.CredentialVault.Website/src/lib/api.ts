import type {
  Alert,
  AcceptExtractionWrite,
  Extraction,
  AssignChecklistWrite,
  AttestationTemplate,
  ChecklistAnswer,
  ChecklistAssignment,
  ChecklistTemplate,
  ClinicianAttestation,
  FcraDisclosure,
  ReviewChecklistWrite,
  SaveAttestationTemplateWrite,
  SignatureRecord,
  SignWrite,
  SubmitChecklistWrite,
  CreateScreeningOrderWrite,
  HealthItemType,
  SaveHealthItemTypeWrite,
  ScreeningOrder,
  ClinicianFile,
  ReportExport,
  ReportExportQuery,
  AtRiskPlacement,
  InsightQuery,
  InsightSummary,
  InsightTrend,
  InsightTrendQuery,
  Assignment,
  AssignmentQuery,
  BuildAssignmentPacketWrite,
  CreateAssignmentWrite,
  CreateFacilityWrite,
  CreateRequirementSetWrite,
  Facility,
  FacilityQuery,
  RequirementSet,
  RequirementSetQuery,
  UpdateAssignmentWrite,
  UpdateFacilityWrite,
  UpdateRequirementSetWrite,
  AlertQuery,
  AutomaticCheckResult,
  Brand,
  ClinicianQuery,
  Clinician,
  CreateClinicianWrite,
  CreateCredentialWrite,
  CreatePacketWrite,
  CreateReferenceRequestWrite,
  ContactPreference,
  CreateMessageWrite,
  CreatedPacket,
  Credential,
  CredentialDocument,
  CompactJurisdiction,
  CredentialQuery,
  CurrentUser,
  ExclusionCheck,
  ExclusionRunResult,
  Listed,
  Message,
  MessageCounts,
  MessagePreview,
  MessageQuery,
  MessageSendResult,
  MessageTemplate,
  Packet,
  PacketAccess,
  Paged,
  PreviewMessageTemplateWrite,
  PublicPacket,
  StaffSetupLink,
  StaffUser,
  CreateStaffUserWrite,
  UpdateStaffUserWrite,
  RecordManualExclusionWrite,
  RecordVerificationWrite,
  ReferenceForm,
  ReferenceRequest,
  SubmitReferenceWrite,
  TokenResult,
  UpdateClinicianWrite,
  UpdateContactPreferenceWrite,
  UpdateMessageTemplateWrite,
  UpdateCredentialWrite,
  Verification,
  VerificationQueueItem,
  VerificationQueueQuery,
  IntegrationStatus,
  VmsSubmission,
  PartnerKey,
  IssuedPartnerKey,
  ClinicianIntegration,
  PushRun,
} from './types'

/**
 * Relative by default, so the same bundle works behind the Vite dev proxy and behind nginx in production with no CORS
 * negotiation and no build-time host.
 */
const BASE = (import.meta.env?.VITE_API_URL as string | undefined) ?? '/api/v1'

/**
 * A failed request. `fieldErrors` carries the API's per-field validation messages keyed by field name, whichever of the
 * two validation shapes produced them (see `fieldErrorsFrom`). Empty when the failure was not about a field.
 */
export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

/**
 * Fired when an authenticated request comes back 401 or 423 (the API's "this token is no longer valid, sign in again").
 * The AuthProvider listens for it and clears the session. 403 is deliberately NOT here: in this API 403 means "your seat
 * may not do that", a normal answer that must not log the user out. A wrong password on the login form is never an
 * authenticated request, so it never triggers this.
 */
export const UNAUTHORIZED_EVENT = 'credentialvault:unauthorized'
const SIGN_IN_AGAIN = new Set([401, 423])

let bearer: string | null = null

/** The one place the session token is held for requests. Set by the AuthProvider; never read by components. */
export function setBearerToken(token: string | null) {
  bearer = token
}

type ErrorBody = {
  errorMessage?: string
  title?: string
  errors?: Record<string, unknown> | { field?: string; message?: string }[]
}

/** Flattens either validation shape to `{ field: [message, ...] }`. Exported for tests. */
export function fieldErrorsFrom(errors: ErrorBody['errors']): Record<string, string[]> {
  const result: Record<string, string[]> = {}
  if (!errors || typeof errors !== 'object') return result
  const add = (field: string, message: unknown) => {
    const text =
      typeof message === 'string'
        ? message
        : message && typeof message === 'object' && 'message' in message
          ? String((message as { message: unknown }).message ?? '')
          : ''
    if (text) (result[field] ??= []).push(text)
  }
  if (Array.isArray(errors)) {
    for (const item of errors) add(item?.field ?? '', item)
  } else {
    for (const [field, messages] of Object.entries(errors)) {
      for (const message of Array.isArray(messages) ? messages : [messages]) add(field, message)
    }
  }
  return result
}

async function readFailure(response: Response, authenticated: boolean): Promise<ApiError> {
  let body: ErrorBody = {}
  try {
    body = (await response.json()) as ErrorBody
  } catch {
    // Not JSON (a proxy error page, an empty body): fall through to the status text.
  }
  const fieldErrors = fieldErrorsFrom(body.errors)
  const firstField = Object.values(fieldErrors)[0]?.[0]
  const message =
    body.errorMessage ?? firstField ?? body.title ?? (response.statusText || `Request failed (${response.status})`)

  if (authenticated && SIGN_IN_AGAIN.has(response.status) && typeof window !== 'undefined') {
    window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
  }
  return new ApiError(response.status, message, fieldErrors)
}

type QueryValue = string | number | boolean | readonly (string | number | boolean)[] | null | undefined
/** Any query object (the query interfaces have no index signature); values are checked at the entry loop. */
type Query = object

/** `PascalCase` keys with repeated keys for lists, which is what ASP.NET binds into `List<T>`. Exported for tests. */
export function toQueryString(query: Query | undefined): string {
  if (!query) return ''
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query) as [string, QueryValue][]) {
    if (value === undefined || value === null || value === '') continue
    const name = key.charAt(0).toUpperCase() + key.slice(1)
    if (Array.isArray(value)) {
      for (const item of value) params.append(name, String(item))
    } else {
      params.append(name, String(value))
    }
  }
  const text = params.toString()
  return text ? `?${text}` : ''
}

interface RequestOptions {
  query?: Query
  body?: unknown
  form?: FormData
  /** False for the anonymous routes: no bearer is sent, so a 401 there is "wrong link", not "signed out". */
  authenticated?: boolean
  /** True for the emailed-link routes: a bare 401 there means the link is spent, so say so in words. */
  link?: boolean
  /** What to ask for; the default is JSON. A file endpoint that names its type refuses anything else. */
  accept?: string
}

async function send(method: string, path: string, options: RequestOptions = {}): Promise<Response> {
  const authenticated = options.authenticated ?? true
  const headers: Record<string, string> = { Accept: options.accept ?? 'application/json' }
  if (authenticated && bearer) headers.Authorization = `Bearer ${bearer}`

  let body: BodyInit | undefined
  if (options.form) {
    body = options.form
  } else if (options.body !== undefined) {
    headers['Content-Type'] = 'application/json'
    body = JSON.stringify(options.body)
  }

  let response: Response
  try {
    response = await fetch(`${BASE}/${path}${toQueryString(options.query)}`, { method, headers, body })
  } catch {
    // The browser's own wording ("Failed to fetch") means nothing to a person.
    throw new ApiError(0, 'Could not reach Credential Vault. Check your connection and try again.')
  }
  if (!response.ok) {
    const failure = await readFailure(response, authenticated && bearer !== null)
    if (options.link && failure.status === 401) {
      throw new ApiError(401, 'This link has expired or has already been used. Ask for a new one.')
    }
    throw failure
  }
  return response
}

async function json<T>(method: string, path: string, options?: RequestOptions): Promise<T> {
  const response = await send(method, path, options)
  return (await response.json()) as T
}

async function none(method: string, path: string, options?: RequestOptions): Promise<void> {
  await send(method, path, options)
}

// ---- auth -------------------------------------------------------------------------------------------------------

export const login = (email: string, password: string) =>
  json<TokenResult>('POST', 'auth/login', { body: { email, password }, authenticated: false })

export const fetchMe = () => json<CurrentUser>('GET', 'auth/me')

export const forgotPassword = (email: string) =>
  none('POST', 'auth/password/forgot', { body: { email }, authenticated: false })

/** The API checks the address the link was issued to as a second factor, so the email travels with the token. */
export const resetPassword = (email: string, token: string, newPassword: string) =>
  none('POST', 'auth/password/reset', { body: { email, token, newPassword }, authenticated: false, link: true })

export const changePassword = (currentPassword: string, newPassword: string) =>
  none('PUT', 'auth/password', { body: { currentPassword, newPassword } })

// ---- brands, clinicians -----------------------------------------------------------------------------------------

export const fetchCompactJurisdictions = () => json<Listed<CompactJurisdiction>>('GET', 'compact-jurisdiction')

export const fetchBrands = () => json<Listed<Brand>>('GET', 'brand')

export const fetchClinicians = (query: ClinicianQuery) => json<Paged<Clinician>>('GET', 'clinician', { query })
export const fetchClinician = (id: string) => json<Clinician>('GET', `clinician/${id}`)
export const fetchMyClinician = () => json<Clinician>('GET', 'clinician/me')
export const createClinician = (model: CreateClinicianWrite) => json<Clinician>('POST', 'clinician', { body: model })
export const updateClinician = (model: UpdateClinicianWrite) => json<Clinician>('PUT', 'clinician', { body: model })
export const deleteClinician = (id: string) => none('DELETE', `clinician/${id}`)

// ---- credentials and documents ----------------------------------------------------------------------------------

export const fetchCredentials = (query: CredentialQuery) => json<Paged<Credential>>('GET', 'credential', { query })
export const createCredential = (model: CreateCredentialWrite) => json<Credential>('POST', 'credential', { body: model })
export const updateCredential = (model: UpdateCredentialWrite) => json<Credential>('PUT', 'credential', { body: model })
export const deleteCredential = (id: string) => none('DELETE', `credential/${id}`)

export const fetchDocuments = (clinicianId: string) =>
  json<Listed<CredentialDocument>>('GET', `credential-document/clinician/${clinicianId}`)

export function uploadDocument(clinicianId: string, file: File, credentialId?: string | null) {
  const form = new FormData()
  form.append('clinicianId', clinicianId)
  if (credentialId) form.append('credentialId', credentialId)
  form.append('file', file)
  return json<CredentialDocument>('POST', 'credential-document', { form })
}

export const deleteDocument = (id: string) => none('DELETE', `credential-document/${id}`)

export const fetchExtraction = (credentialDocumentId: string) => json<Extraction>('GET', `credential-document/${credentialDocumentId}/extraction`)
export const acceptExtraction = (model: AcceptExtractionWrite) =>
  json<Extraction>('POST', `credential-document/${model.credentialDocumentId}/extraction/acceptance`, { body: model })
export const dismissExtraction = (credentialDocumentId: string) => json<Extraction>('PUT', `credential-document/${credentialDocumentId}/extraction/dismissal`)

/** Downloads a stored file through the authenticated API, then hands it to the browser as a save. */
export async function downloadDocument(id: string, fileName: string) {
  const response = await send('GET', `credential-document/${id}/content`)
  const url = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.rel = 'noopener noreferrer'
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}

// ---- verification and exclusion checks --------------------------------------------------------------------------

export const fetchVerificationQueue = (query: VerificationQueueQuery) =>
  json<Paged<VerificationQueueItem>>('GET', 'verification/queue', { query })

export const fetchVerificationHistory = (credentialId: string) =>
  json<Listed<Verification>>('GET', `verification/credential/${credentialId}/history`)

export const recordVerification = (model: RecordVerificationWrite) =>
  json<Verification>('POST', 'verification', { body: model })

export const runAutomaticCheck = (credentialId: string) =>
  json<AutomaticCheckResult>('POST', `verification/credential/${credentialId}/automatic`)

export const fetchExclusionChecks = (clinicianId: string) =>
  json<Listed<ExclusionCheck>>('GET', `exclusion-check/clinician/${clinicianId}`)

export const runExclusionCheck = (clinicianId: string) =>
  json<ExclusionRunResult>('POST', `exclusion-check/clinician/${clinicianId}/run`)

export const recordManualExclusion = (model: RecordManualExclusionWrite) =>
  json<ExclusionCheck>('POST', 'exclusion-check/manual', { body: model })

// ---- alerts -----------------------------------------------------------------------------------------------------

export const fetchAlerts = (query: AlertQuery) => json<Paged<Alert>>('GET', 'alert', { query })
export const acknowledgeAlert = (id: string) => json<Alert>('PUT', `alert/${id}/acknowledge`)

// ---- references -------------------------------------------------------------------------------------------------

export const fetchReferences = (clinicianId: string) =>
  json<Listed<ReferenceRequest>>('GET', `reference/clinician/${clinicianId}`)

export const requestReference = (model: CreateReferenceRequestWrite) =>
  json<ReferenceRequest>('POST', 'reference', { body: model })

export const verifyReference = (id: string) => json<ReferenceRequest>('PUT', `reference/${id}/verify`)

/** Anonymous: the referee form behind an emailed link. */
export const fetchReferenceForm = (token: string) =>
  json<ReferenceForm>('GET', `reference/form/${encodeURIComponent(token)}`, { authenticated: false })

export const submitReference = (model: SubmitReferenceWrite) =>
  none('POST', 'reference/form', { body: model, authenticated: false, link: true })

// ---- staff seats ---

export const fetchStaff = () => json<Listed<StaffUser>>('GET', 'staff')
export const createStaff = (model: CreateStaffUserWrite) => json<StaffSetupLink>('POST', 'staff', { body: model })
export const updateStaff = (model: UpdateStaffUserWrite) => json<StaffUser>('PUT', 'staff', { body: model })
export const createStaffSetupLink = (staffUserId: string) => json<StaffSetupLink>('POST', `staff/${staffUserId}/setup-link`)

// ---- packets ----------------------------------------------------------------------------------------------------

export const fetchPackets = (clinicianId: string) =>
  json<Listed<Packet>>('GET', `packet/clinician/${clinicianId}`)

export const fetchPacketAccess = (packetId: string) => json<Listed<PacketAccess>>('GET', `packet/${packetId}/access`)
/** Anonymous download link for one evidence file of a packet; the token in the path is the credential. */
export const packetDocumentUrl = (token: string, credentialDocumentId: string) =>
  `${BASE}/packet/${encodeURIComponent(token)}/document/${credentialDocumentId}`

/** Anonymous download link for the packet PDF; the token in the path is the credential, and each download is logged as a view. */
export const packetPdfUrl = (token: string) => `${BASE}/packet/${encodeURIComponent(token)}/pdf`
export const downloadPacketPdf = (packetId: string, title: string) =>
  downloadFile(`packet/${packetId}/pdf`, `${title.trim().replace(/[^A-Za-z0-9]+/g, '-')}.pdf`)

export const createPacket = (model: CreatePacketWrite) => json<CreatedPacket>('POST', 'packet', { body: model })
export const revokePacket = (packetId: string) => json<Packet>('PUT', `packet/${packetId}/revoke`)

/** Anonymous: what the recipient of a packet link sees. Every view is logged server-side. */
export const fetchPublicPacket = (token: string) =>
  json<PublicPacket>('GET', `packet/${encodeURIComponent(token)}`, { authenticated: false })

// ---- messages ---------------------------------------------------------------------------------------------------

export const fetchMessages = (query: MessageQuery) => json<Paged<Message>>('GET', 'message', { query })
export const fetchMessageCounts = () => json<MessageCounts>('GET', 'message/counts')
export const fetchMessage = (id: string) => json<Message>('GET', `message/${id}`)
export const sendMessage = (model: CreateMessageWrite) => json<MessageSendResult>('POST', 'message', { body: model })

export const fetchMessageTemplates = () => json<Listed<MessageTemplate>>('GET', 'message-template')
export const updateMessageTemplate = (model: UpdateMessageTemplateWrite) =>
  json<MessageTemplate>('PUT', 'message-template', { body: model })
export const previewMessageTemplate = (model: PreviewMessageTemplateWrite) =>
  json<MessagePreview>('POST', 'message-template/preview', { body: model })

export const fetchContactPreference = (clinicianId: string) =>
  json<ContactPreference>('GET', `clinician/${clinicianId}/contact-preference`)
export const updateContactPreference = (model: UpdateContactPreferenceWrite) =>
  json<ContactPreference>('PUT', `clinician/${model.clinicianId}/contact-preference`, { body: model })

// ---- facilities, requirement sets, assignments -----------------------------------------------------------------

export const fetchFacilities = (query: FacilityQuery) => json<Paged<Facility>>('GET', 'facility', { query })
export const fetchFacility = (id: string) => json<Facility>('GET', `facility/${id}`)
export const createFacility = (model: CreateFacilityWrite) => json<Facility>('POST', 'facility', { body: model })
export const updateFacility = (model: UpdateFacilityWrite) => json<Facility>('PUT', 'facility', { body: model })

export const fetchRequirementSets = (query: RequirementSetQuery) => json<Paged<RequirementSet>>('GET', 'requirement-set', { query })
export const fetchRequirementSet = (id: string) => json<RequirementSet>('GET', `requirement-set/${id}`)
export const createRequirementSet = (model: CreateRequirementSetWrite) =>
  json<RequirementSet>('POST', 'requirement-set', { body: model })
export const updateRequirementSet = (model: UpdateRequirementSetWrite) =>
  json<RequirementSet>('PUT', 'requirement-set', { body: model })

export const fetchAssignments = (query: AssignmentQuery) => json<Paged<Assignment>>('GET', 'assignment', { query })
export const fetchAssignment = (id: string) => json<Assignment>('GET', `assignment/${id}`)
export const createAssignment = (model: CreateAssignmentWrite) => json<Assignment>('POST', 'assignment', { body: model })
export const updateAssignment = (model: UpdateAssignmentWrite) => json<Assignment>('PUT', 'assignment', { body: model })
export const requestMissingItems = (id: string) => json<MessageSendResult>('POST', `assignment/${id}/request-missing`)
export const buildAssignmentPacket = (model: BuildAssignmentPacketWrite) =>
  json<CreatedPacket>('POST', `assignment/${model.assignmentId}/packet`, { body: model })

export const fetchInsightSummary = (query: InsightQuery) => json<InsightSummary>('GET', 'insight/summary', { query })
export const fetchInsightTrend = (query: InsightTrendQuery) => json<InsightTrend>('GET', 'insight/trend', { query })
export const fetchAtRisk = (query: InsightQuery) => json<Listed<AtRiskPlacement>>('GET', 'insight/at-risk', { query })

// ---- audit exports ----------------------------------------------------------------------------------------------

/** `daysAgo` counts back from today (UTC): 0 is today. */
export const fetchClinicianFile = (clinicianId: string, daysAgo: number) =>
  json<ClinicianFile>('GET', `clinician/${clinicianId}/file`, { query: { daysAgo } })

/** Fetches a file through the authenticated API and hands it to the browser as a save. */
export async function downloadFile(path: string, fileName: string, query?: Query) {
  const response = await send('GET', path, { query, accept: '*/*' })
  const url = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.rel = 'noopener noreferrer'
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}

export const fetchReportExports = (query: ReportExportQuery) => json<Paged<ReportExport>>('GET', 'report-export', { query })
export const downloadReport = (path: string, fileName: string, query: Query) => downloadFile(path, fileName, query)

export const downloadClinicianFilePdf = (clinicianId: string, daysAgo: number, asOf: string, name: string) =>
  downloadFile(`clinician/${clinicianId}/file.pdf`, `clinician-file-${name.replace(/\s+/g, '-')}-${asOf}.pdf`, { daysAgo })

// ---- health items and screening ---------------------------------------------------------------------------------

export const fetchHealthItemTypes = () => json<Listed<HealthItemType>>('GET', 'health-item-type')
export const saveHealthItemType = (model: SaveHealthItemTypeWrite) => json<HealthItemType>('PUT', 'health-item-type', { body: model })

export const fetchScreeningOrders = (clinicianId: string) => json<Listed<ScreeningOrder>>('GET', 'screening-order', { query: { clinicianId } })
export const createScreeningOrder = (model: CreateScreeningOrderWrite) => json<ScreeningOrder>('POST', 'screening-order', { body: model })
export const cancelScreeningOrder = (screeningOrderId: string) => json<ScreeningOrder>('PUT', `screening-order/${screeningOrderId}/cancel`)

// ---- signatures, checklists and attestations --------------------------------------------------------------------

export const fetchFcraDisclosure = (clinicianId: string) => json<FcraDisclosure>('GET', 'signature/fcra-disclosure', { query: { clinicianId } })
export const signFcraDisclosure = (model: SignWrite) => json<SignatureRecord>('POST', 'signature/fcra-disclosure', { body: model })

export const fetchChecklists = (clinicianId: string) => json<Listed<ChecklistAssignment>>('GET', 'checklist', { query: { clinicianId } })
export const fetchChecklist = (checklistAssignmentId: string) => json<ChecklistAssignment>('GET', `checklist/${checklistAssignmentId}`)
export const fetchChecklistTemplates = () => json<Listed<ChecklistTemplate>>('GET', 'checklist/template')
export const assignChecklist = (model: AssignChecklistWrite) => json<ChecklistAssignment>('POST', 'checklist', { body: model })
export const saveChecklistAnswers = (checklistAssignmentId: string, answers: ChecklistAnswer[]) =>
  json<ChecklistAssignment>('PUT', `checklist/${checklistAssignmentId}/answers`, { body: { checklistAssignmentId, answers } })
export const submitChecklist = (checklistAssignmentId: string, model: Omit<SubmitChecklistWrite, 'checklistAssignmentId'>) =>
  json<ChecklistAssignment>('POST', `checklist/${checklistAssignmentId}/submission`, { body: { checklistAssignmentId, ...model } })
export const reviewChecklist = (checklistAssignmentId: string, model: Omit<ReviewChecklistWrite, 'checklistAssignmentId'>) =>
  json<ChecklistAssignment>('POST', `checklist/${checklistAssignmentId}/review`, { body: { checklistAssignmentId, ...model } })
export const downloadChecklistPdf = (checklistAssignmentId: string, name: string) =>
  downloadFile(`checklist/${checklistAssignmentId}/pdf`, `checklist-${name.replace(/\s+/g, '-')}.pdf`)

export const fetchAttestationTemplates = () => json<Listed<AttestationTemplate>>('GET', 'attestation/template')
export const saveAttestationTemplate = (model: SaveAttestationTemplateWrite) => json<AttestationTemplate>('PUT', 'attestation/template', { body: model })
export const fetchAttestations = (clinicianId: string) => json<Listed<ClinicianAttestation>>('GET', 'attestation', { query: { clinicianId } })
export const signAttestation = (attestationTemplateId: string, model: SignWrite) =>
  json<ClinicianAttestation>('POST', 'attestation/signature', { body: { attestationTemplateId, ...model } })
export const requestAttestation = (clinicianId: string, attestationTemplateId: string) =>
  json<ClinicianAttestation>('POST', 'attestation/request', { body: { clinicianId, attestationTemplateId } })

// ---- integrations -----------------------------------------------------------------------------------------------

export const fetchIntegrationStatus = () => json<IntegrationStatus>('GET', 'integration')
export const fetchClinicianIntegration = (clinicianId: string) => json<ClinicianIntegration>('GET', `integration/clinician/${clinicianId}`)
export const pushHirehubNow = () => json<PushRun>('POST', 'integration/hirehub/push')
export const fetchPartnerKeys = () => json<Listed<PartnerKey>>('GET', 'partner-key')
export const issuePartnerKey = (name: string) => json<IssuedPartnerKey>('POST', 'partner-key', { body: { name } })
export const revokePartnerKey = (partnerApiKeyId: string) => json<PartnerKey>('PUT', `partner-key/${partnerApiKeyId}/revocation`)

export const fetchVmsSubmissions = (assignmentId: string) => json<Listed<VmsSubmission>>('GET', `vms/assignment/${assignmentId}/submission`)
export const submitToVms = (assignmentId: string) => json<VmsSubmission>('POST', `vms/assignment/${assignmentId}/submission`)
