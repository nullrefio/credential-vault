import { expect, type Browser, type BrowserContext, type Page, type Route } from '@playwright/test'
import { installApi, PASSWORD, TODAY, World } from './world'

/**
 * Shared kit for the screen-by-screen suites.
 *
 * `world.ts` is the original in-memory API stand-in and is left untouched. This file layers a second route handler on top of it
 * (Playwright asks the most recently registered route first, and `route.fallback()` hands a request down to the older one), so
 * the new suites get everything the old one lacked: credential, clinician, document, exclusion and reference writes, the referee
 * form, the Credentialer and Recruiter seats, failure injection and a request log.
 */

export type Seat = 'admin' | 'credentialer' | 'recruiter' | 'viewer' | 'executive' | 'clinician'

export const EMAIL: Record<Seat, string> = {
  admin: 'admin@test.com',
  credentialer: 'credentialer@test.com',
  recruiter: 'recruiter@test.com',
  viewer: 'viewer@test.com',
  executive: 'executive@test.com',
  clinician: 'clinician1@test.com',
}

const VIEWER = [
  'ClinicianView',
  'CredentialView',
  'DocumentView',
  'VerificationView',
  'ExclusionView',
  'AlertView',
  'ReferenceView',
  'PacketView',
  'MessageView',
  'AssignmentView',
  'FacilityView',
  'ChecklistView',
]
const RECRUITER = [
  ...VIEWER,
  'ClinicianEdit',
  'CredentialEdit',
  'CredentialDelete',
  'DocumentUpload',
  'DocumentDelete',
  'ExclusionRun',
  'AlertAcknowledge',
  'ReferenceRequest',
  'PacketCreate',
  'PacketRevoke',
  'MessageSend',
  'AssignmentEdit',
  'ScreeningOrder',
  'ChecklistAssign',
]
const CREDENTIALER = [...RECRUITER, 'VerificationPerform', 'ReferenceVerify', 'FacilityEdit', 'ReportExport', 'HealthRecordView', 'ChecklistReview']
const ADMIN = [...CREDENTIALER, 'ClinicianDelete', 'StaffView', 'StaffEdit', 'TemplateEdit', 'AssignmentRates', 'InsightsView', 'IntegrationView', 'IntegrationManage']

const EXECUTIVE = [...VIEWER, 'InsightsView', 'AssignmentRates', 'ReportExport']

export const PERMISSIONS: Record<'Admin' | 'Credentialer' | 'Recruiter' | 'Viewer' | 'Executive', string[]> = {
  Executive: EXECUTIVE,
  Admin: ADMIN,
  Credentialer: CREDENTIALER,
  Recruiter: RECRUITER,
  Viewer: VIEWER,
}

type Json = Record<string, unknown>

export interface Override {
  method?: string
  match: RegExp
  status?: number
  body?: unknown
  /** How many matching requests to affect; omitted means every one. */
  times?: number
  delayMs?: number
  abort?: boolean
}

interface Doc {
  credentialDocumentId: string
  clinicianId: string
  credentialId: string | null
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedTimestamp: string
}

interface Referee {
  referenceRequestId: string
  clinicianId: string
  refereeName: string
  refereeEmail: string
  status: string
  requestedTimestamp: string
  expiresTimestamp: string
  token: string
  response: Json | null
}

export interface ClinicianRow extends Json {
  clinicianId: string
  npi: string | null
  firstName: string | null
  lastName: string | null
  profession: string | null
  email: string
  brandId: string
  brand: string
}

const BRANDS = [
  { brandId: 'b-1', name: 'Northline Staffing', isActive: true },
  { brandId: 'b-2', name: 'Harbor Allied', isActive: true },
]

/** Everything a test can poke at besides the `World`: stored files, referees, failures to inject and the request log. */
/** The demo reader in the mock: the same two file-name shapes as the real simulated reader. */
function readFileName(fileName: string): Json {
  const name = fileName.replace(/\.[^.]+$/, '')
  const f = (value: string, confidence: number) => ({ value, confidence })
  const license = /^license-([A-Za-z]{2})-([A-Za-z]+)-([A-Za-z0-9]+)-(\d{4}-\d{2}-\d{2})$/.exec(name)
  if (license)
    return { status: 'Ready', extractor: 'Demo reader', error: null, type: 'StateLicense', subType: f(license[2].toUpperCase(), 0.9), number: f(license[3], 0.97), issuingState: f(license[1].toUpperCase(), 0.98),
      issuingBody: f(`${license[1].toUpperCase()} Board of Nursing`, 0.84), expiryDate: f(license[4], 0.93), issueDate: null, holderName: null, credentialId: null }
  const kinds: Record<string, [string, string, string]> = { bls: ['LifeSupportCertificate', 'BLS', 'American Heart Association'], tb: ['TbTest', 'TB (IGRA)', ''] }
  const kind = /^([a-z]+)-(\d{4}-\d{2}-\d{2})$/i.exec(name)
  if (kind && kinds[kind[1].toLowerCase()]) {
    const [type, subType, issuer] = kinds[kind[1].toLowerCase()]
    const expires = type === 'LifeSupportCertificate'
    return { status: 'Ready', extractor: 'Demo reader', error: null, type, subType: f(subType, 0.91), number: null, issuingState: null, issuingBody: issuer ? f(issuer, 0.86) : null,
      issueDate: expires ? null : f(kind[2], 0.94), expiryDate: expires ? f(kind[2], 0.92) : null, holderName: null, credentialId: null }
  }
  return { status: 'NotRead', extractor: 'Demo reader', error: 'Nothing could be read from this file.', type: null, credentialId: null }
}

export class Scenario {
  overrides: (Override & { used: number })[] = []
  log: { method: string; path: string; query: string }[] = []
  exports: Record<string, unknown>[] = []
  clinicians: ClinicianRow[] = [
    {
      clinicianId: 'c-dana',
      npi: '1912345670',
      firstName: 'Dana',
      lastName: 'Reyes',
      profession: 'Registered Nurse',
      email: 'dana.reyes@example.com',
      brandId: 'b-1',
      brand: 'Northline Staffing',
    },
    {
      clinicianId: 'c-omar',
      npi: '1923456781',
      firstName: 'Omar',
      lastName: 'Haddad',
      profession: 'Physician Assistant',
      email: 'omar.haddad@example.com',
      brandId: 'b-1',
      brand: 'Northline Staffing',
    },
    {
      clinicianId: 'c-ines',
      npi: null,
      firstName: 'Ines',
      lastName: 'Albrecht',
      profession: 'Physical Therapist',
      email: 'ines.albrecht@example.com',
      brandId: 'b-2',
      brand: 'Harbor Allied',
    },
  ]
  docs: Doc[] = [
    {
      credentialDocumentId: 'd-1',
      clinicianId: 'c-dana',
      credentialId: 'k-1',
      fileName: 'tx-board-lookup.png',
      contentType: 'image/png',
      sizeBytes: 182_400,
      uploadedTimestamp: '2026-10-02T06:12:00',
    },
  ]
  exclusions: Record<string, Json[]> = {
    'c-dana': [
      {
        exclusionCheckId: 'x-1',
        clinicianId: 'c-dana',
        listName: 'OIG LEIE',
        source: 'NpiDataExclusion',
        outcome: 'Clear',
        checkedTimestamp: '2026-10-20T03:00:00',
        detail: null,
      },
    ],
    'c-ines': [
      {
        exclusionCheckId: 'x-2',
        clinicianId: 'c-ines',
        listName: 'OIG LEIE',
        source: 'NpiDataExclusion',
        outcome: 'Listed',
        checkedTimestamp: '2026-10-20T03:00:00',
        detail: null,
      },
    ],
  }
  referees: Referee[] = [
    {
      referenceRequestId: 'r-1',
      clinicianId: 'c-dana',
      refereeName: 'Dr. Helen Park',
      refereeEmail: 'helen.park@example.org',
      status: 'Received',
      requestedTimestamp: '2026-10-08T09:00:00',
      expiresTimestamp: '2026-10-22T09:00:00',
      token: 'ref-seed',
      response: {
        relationship: 'Charge physician',
        howLong: '3 years',
        rating: 5,
        wouldRecommend: true,
        comments: 'Calm under pressure and thorough with handoffs.',
      },
    },
  ]
  /** What the "try the automatic check" button answers. */
  automatic: Json = {
    requiresManual: true,
    message: 'No matching license was found on the NPPES record. A person needs to check it.',
  }
  /** When true the exclusion run reports the data service as unreachable. */
  exclusionUnavailable = false
  /** When set, the next exclusion run finds the clinician on a list. */
  exclusionListed = false
  seq = 100
  healthItemTypes: Json[] = [
    { healthItemTypeId: 'h-1', credentialType: 'Immunization', subType: 'Hepatitis B', validityKind: 'None', validityAmount: null, seasonEndMonth: null, seasonEndDay: null, allowsDeclination: true, isActive: true },
    { healthItemTypeId: 'h-2', credentialType: 'Immunization', subType: 'Influenza', validityKind: 'SeasonEnd', validityAmount: null, seasonEndMonth: 3, seasonEndDay: 31, allowsDeclination: true, isActive: true },
    { healthItemTypeId: 'h-3', credentialType: 'TbTest', subType: 'IGRA', validityKind: 'Months', validityAmount: 12, seasonEndMonth: null, seasonEndDay: null, allowsDeclination: false, isActive: true },
    { healthItemTypeId: 'h-4', credentialType: 'BackgroundCheck', subType: 'Standard', validityKind: 'Months', validityAmount: 12, seasonEndMonth: null, seasonEndDay: null, allowsDeclination: false, isActive: true },
  ]
  /** Each entry is a screening order; `polls` counts how many times it has been read, which is what moves it along. */
  screeningOrders: Json[] = []
  /** Skills checklists and attestations (Part H). Templates are small on purpose: two sections, three skills. */
  checklistTemplates: Json[] = [
    { checklistTemplateId: 'ct-icu', name: 'ICU RN skills checklist', profession: 'Registered Nurse', specialty: 'ICU', version: 1, isActive: true, itemCount: 3,
      sections: [{ title: 'Lines and drips', items: [{ key: 's1i1', text: 'Central line care' }, { key: 's1i2', text: 'Vasoactive drips' }] }, { title: 'Ventilation', items: [{ key: 's2i1', text: 'Ventilator management' }] }] },
    { checklistTemplateId: 'ct-ed', name: 'ED RN skills checklist', profession: 'Registered Nurse', specialty: 'ED', version: 1, isActive: true, itemCount: 1,
      sections: [{ title: 'Triage', items: [{ key: 's1i1', text: 'ESI triage' }] }] },
  ]
  checklists: Json[] = []
  attestationTemplates: Json[] = [
    { attestationTemplateId: 'at-hipaa', name: 'HIPAA privacy and security', body: 'I understand my duty to protect patient information and will access it only as my work requires.', version: 1, requiresSignature: true, validityMonths: 12, isActive: true },
    { attestationTemplateId: 'at-fire', name: 'Fire and electrical safety', body: 'I have read the fire and electrical safety rules and will follow them on every unit.', version: 1, requiresSignature: true, validityMonths: null, isActive: true },
  ]
  /** attestationTemplateId -> signed record for Dana. */
  attestationSignatures: Record<string, Json> = {}
  fcraSignature: Json | null = null
  hirehubPushes = 0
  partnerKeys: Json[] = []
  vmsSubmissions: Json[] = []
  hirehubFailure: string | null = null
  /** What the demo reader found per uploaded document id (Part I). */
  extractions: Record<string, Json> = {}
  /** The outbox the message screens read. Tests push rows or watch it grow. */
  messages: Json[] = []
  smsOptIn = false
  templates: Json[] = [
    { templateId: 't-1', key: 'renewal-reminder', channel: 'Email', subject: 'Your {{credentialName}} is due', body: 'Hello {{firstName}}, your {{credentialName}} expires soon.\n{{signOff}}', isActive: true, description: 'Sent before a credential expires.', placeholders: ['firstName', 'credentialName', 'signOff', 'siteName'] },
    { templateId: 't-2', key: 'renewal-reminder', channel: 'Sms', subject: null, body: '{{firstName}}, your {{credentialName}} expires soon.', isActive: true, description: 'Text version.', placeholders: ['firstName', 'credentialName'] },
  ]

  facilities: Json[] = [
    { facilityId: 'f-1', name: 'Mercy General', city: 'Austin', state: 'TX', vmsKind: 'None', vmsFacilityCode: null, isActive: true },
    { facilityId: 'f-2', name: 'Lakeside Medical', city: 'Tampa', state: 'FL', vmsKind: 'Generic', vmsFacilityCode: 'LK-204', isActive: true },
  ]
  requirementSets: Json[] = [
    {
      requirementSetId: 'rs-lib', facilityId: null, facilityName: null, name: 'Library: ICU nurse', profession: 'Registered Nurse', unit: 'ICU', isActive: true, isLibrary: true,
      items: [
        { requirementItemId: 'ri-l1', credentialType: 'StateLicense', subType: null, mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: true, isOptional: false, notes: null, sortOrder: 0 },
        { requirementItemId: 'ri-l2', credentialType: 'LifeSupportCertificate', subType: 'BLS', mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: false, isOptional: false, notes: null, sortOrder: 1 },
      ],
    },
    {
      requirementSetId: 'rs-1', facilityId: 'f-1', facilityName: 'Mercy General', name: 'Mercy General ICU RN', profession: 'Registered Nurse', unit: 'ICU', isActive: true, isLibrary: false,
      items: [
        { requirementItemId: 'ri-1', credentialType: 'StateLicense', subType: null, mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: false, isOptional: false, notes: null, sortOrder: 0 },
        { requirementItemId: 'ri-2', credentialType: 'LifeSupportCertificate', subType: 'ACLS', mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: false, isOptional: false, notes: null, sortOrder: 1 },
        { requirementItemId: 'ri-3', credentialType: 'LifeSupportCertificate', subType: 'BLS', mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: false, isOptional: false, notes: null, sortOrder: 2 },
      ],
    },
  ]
  assignments: Json[] = [
    { assignmentId: 'as-1', clinicianId: 'c-dana', facilityId: 'f-1', requirementSetId: 'rs-1', unit: 'ICU', startDate: '2026-11-02', endDate: '2027-01-30', status: 'Pending', billRateHourly: 98.5, hoursPerWeek: 36 },
    { assignmentId: 'as-2', clinicianId: 'c-omar', facilityId: 'f-2', requirementSetId: 'rs-lib', unit: null, startDate: '2027-02-01', endDate: '2027-05-01', status: 'Confirmed', billRateHourly: null, hoursPerWeek: null },
  ]

  fail(
    method: string | undefined,
    match: RegExp,
    status: number,
    options: { times?: number; title?: string; body?: unknown; delayMs?: number } = {},
  ) {
    this.overrides.push({
      method,
      match,
      status,
      body: options.body ?? { title: options.title ?? `Injected ${status}`, status },
      times: options.times,
      delayMs: options.delayMs,
      used: 0,
    })
  }

  abort(method: string | undefined, match: RegExp, times?: number) {
    this.overrides.push({ method, match, abort: true, times, used: 0 })
  }

  slow(method: string | undefined, match: RegExp, delayMs: number) {
    this.overrides.push({ method, match, delayMs, used: 0 })
  }

  count(method: string, match: RegExp) {
    return this.log.filter((r) => r.method === method && match.test(r.path)).length
  }

  /** Adds `count` clinicians with generated names, last names ascending so paging is predictable. */
  addClinicians(count: number) {
    for (let i = 1; i <= count; i++) {
      const n = String(i).padStart(3, '0')
      this.clinicians.push({
        clinicianId: `c-gen-${n}`,
        npi: null,
        firstName: 'Gen',
        lastName: `Zeta${n}`,
        profession: 'Registered Nurse',
        email: `gen${n}@example.com`,
        brandId: 'b-2',
        brand: 'Harbor Allied',
      })
    }
  }
}

const json = (route: Route, body: unknown, status = 200) =>
  route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })
const problem = (route: Route, status: number, title: string, errors?: Record<string, string[]>) =>
  route.fulfill({
    status,
    contentType: 'application/problem+json',
    body: JSON.stringify(errors ? { title, status, errors } : { title, status }),
  })

function daysFrom(date: string | null): number | null {
  if (!date) return null
  const ms = Date.parse(`${date}T00:00:00Z`) - Date.parse(`${TODAY}T00:00:00Z`)
  return Math.round(ms / 86_400_000)
}

function paged<T>(items: T[], url: URL) {
  const pageNumber = Number(url.searchParams.get('PageNumber') ?? '1')
  const pageSize = Number(url.searchParams.get('PageSize') ?? '25')
  return {
    items: items.slice((pageNumber - 1) * pageSize, pageNumber * pageSize),
    pageNumber,
    pageSize,
    totalItems: items.length,
    totalPages: Math.max(1, Math.ceil(items.length / pageSize)),
  }
}

export interface Session {
  context: BrowserContext
  page: Page
  world: World
  scenario: Scenario
  /** Console errors and uncaught page errors seen so far, ignoring the browser's own log line for a failed HTTP status. */
  problems: string[]
}

export async function install(context: BrowserContext, world: World, scenario: Scenario) {
  // Fonts come from Google; keep the suite hermetic and the console quiet.
  await context.route(/fonts\.(googleapis|gstatic)\.com/, (route) =>
    route.fulfill({ status: 200, contentType: 'text/css', body: '' }),
  )
  await installApi(context, world)

  // The two extra seats the original world does not know.
  for (const [email, name, role] of [
    ['credentialer@test.com', 'Casey Credentialer', 'Credentialer'],
    ['recruiter@test.com', 'Riley Recruiter', 'Recruiter'],
    ['executive@test.com', 'Marcus Bell', 'Executive'],
  ] as const) {
    if (!world.staff.some((s) => s.email === email)) {
      world.staff.push({
        staffUserId: `s-${role}`,
        email,
        displayName: name,
        role,
        isActive: true,
        lastLoginTimestamp: null,
      })
      world.passwords[email] = PASSWORD
    }
  }

  await context.route('**/api/v1/**', async (route) => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace(/^\/api\/v1\//, '')
    const segments = path.split('/')
    const method = request.method()
    scenario.log.push({ method, path, query: url.search })

    for (const o of scenario.overrides) {
      if (o.method && o.method !== method) continue
      if (!o.match.test(path)) continue
      if (o.times !== undefined && o.used >= o.times) continue
      o.used++
      if (o.delayMs) await new Promise((r) => setTimeout(r, o.delayMs))
      if (o.abort) return route.abort('failed')
      if (o.status)
        return route.fulfill({
          status: o.status,
          contentType: 'application/problem+json',
          body: JSON.stringify(o.body ?? { title: `Injected ${o.status}`, status: o.status }),
        })
    }

    let body: Json = {}
    try {
      if (request.postData() && request.headers()['content-type']?.includes('json'))
        body = JSON.parse(request.postData()!)
    } catch {
      body = {}
    }

    // ---- anonymous ----
    if (method === 'POST' && path === 'auth/password/forgot') return route.fulfill({ status: 204 })

    if (method === 'GET' && segments[0] === 'reference' && segments[1] === 'form') {
      const r = scenario.referees.find((x) => x.token === decodeURIComponent(segments[2]))
      if (!r || r.status !== 'Requested') return problem(route, 401, 'Unauthorized')
      const owner = scenario.clinicians.find((c) => c.clinicianId === r.clinicianId)!
      return json(route, {
        refereeName: r.refereeName,
        clinicianName: `${owner.firstName} ${owner.lastName}`,
        profession: owner.profession,
        expiresTimestamp: r.expiresTimestamp,
      })
    }
    if (method === 'POST' && path === 'reference/form') {
      const r = scenario.referees.find((x) => x.token === body.token)
      if (!r || r.status !== 'Requested') return problem(route, 401, 'Unauthorized')
      if (body.declined) {
        r.status = 'Declined'
      } else {
        r.status = 'Received'
        r.response = {
          relationship: body.relationship ?? null,
          howLong: body.howLong ?? null,
          rating: body.rating ?? null,
          wouldRecommend: body.wouldRecommend ?? null,
          comments: body.comments ?? null,
        }
      }
      return route.fulfill({ status: 204 })
    }

    // Everything below needs a session; the original world answers the 401 for a missing token, so only act when there is one.
    const bearer = request.headers()['authorization']?.replace('Bearer ', '') ?? ''
    const email = bearer.startsWith('tok-') ? bearer.slice(4) : null
    if (!email) return route.fallback()
    const isClinician = email.startsWith('clinician')
    const seatRow = world.staff.find((s) => s.email === email)
    const role = (seatRow?.role ?? 'Admin') as keyof typeof PERMISSIONS
    const perms = isClinician ? [] : PERMISSIONS[role]
    const can = (p: string) => perms.includes(p)

    // Every request from a seat that has been switched off is refused, as the real API does.
    if (seatRow && !seatRow.isActive) return problem(route, 401, 'Unauthorized')

    if (path === 'auth/me') {
      if (isClinician)
        return json(route, {
          userId: 'c-dana',
          clinicianId: 'c-dana',
          role: 'clinician',
          displayName: 'Dana Reyes',
          permissions: [],
        })
      return json(route, {
        userId: seatRow?.staffUserId ?? 's-1',
        role: 'staff',
        displayName: seatRow?.displayName ?? 'Staff',
        seatRole: role,
        permissions: perms,
      })
    }
    if (method === 'PUT' && path === 'auth/password') return route.fulfill({ status: 204 })

    if (path === 'compact-jurisdiction')
      return json(route, { items: [['TX', 'Implemented'], ['FL', 'Implemented'], ['MA', 'NotYetImplemented']].map(([stateCode, implementationStatus]) => ({ stateCode, compact: 'NLC', isMember: true, implementationStatus, effectiveDate: null, verifiedOn: '2026-10-27' })) })
    if (path === 'brand') return json(route, { items: BRANDS })

    // ---- health items and screening ----
    if (path === 'health-item-type') {
      if (method === 'GET') return json(route, { items: scenario.healthItemTypes })
      if (method === 'PUT') {
        if (!can('TemplateEdit')) return problem(route, 403, 'Forbidden')
        if (!String(body.subType ?? '').trim()) return problem(route, 422, 'Validation failed', { SubType: ['Name the item.'] })
        const existing = scenario.healthItemTypes.find((t) => t.healthItemTypeId === body.healthItemTypeId)
        const row = { ...(existing ?? { healthItemTypeId: `h-new-${scenario.seq++}` }), ...body }
        if (existing) Object.assign(existing, row)
        else scenario.healthItemTypes.push(row)
        return json(route, row)
      }
    }
    if (segments[0] === 'screening-order') {
      const view = (o: Json) => {
        const seeResults = isClinician || can('HealthRecordView')
        return { ...o, polls: undefined, outcome: seeResults && o.status === 'Complete' ? o.outcome : null, credentialId: seeResults ? o.credentialId : null }
      }
      if (method === 'GET') {
        const mine = scenario.screeningOrders.filter((o) => o.clinicianId === url.searchParams.get('ClinicianId'))
        for (const o of mine) {
          if (o.status === 'Cancelled' || o.status === 'Complete') continue
          const polls = (o.polls as number) + 1
          o.polls = polls
          o.status = polls >= 4 ? 'Complete' : polls === 3 ? 'InProgress' : polls === 2 ? 'Invited' : 'Ordered'
          if (o.status === 'Complete') {
            o.outcome = 'Clear'
            o.completedTimestamp = `${TODAY}T10:01:00`
            const owner = scenario.clinicians.find((c) => c.clinicianId === o.clinicianId)
            const credentialId = `k-scr-${scenario.seq++}`
            const kind = o.kind === 'DrugScreen' ? 'DrugScreen' : 'BackgroundCheck'
            world.credentials.push({
              credentialId, clinicianId: o.clinicianId as string, clinicianFirstName: owner?.firstName ?? '', clinicianLastName: owner?.lastName ?? '', type: kind, subType: kind === 'DrugScreen' ? '10-panel' : 'Standard',
              issuingBody: o.vendor as string, issuingState: null, number: o.vendorReference as string, issueDate: TODAY, expiryDate: '2027-10-24', status: 'Verified',
              statusTimestamp: `${TODAY}T10:01:00`, daysUntilExpiry: 365, isMultistate: false, compactJurisdiction: null, latestCheckSource: 'ScreeningVendor', result: kind === 'DrugScreen' ? 'Negative' : 'Clear', resultDate: TODAY, isRestricted: false,
            } as never)
            o.credentialId = credentialId
          }
        }
        return json(route, { items: mine.map(view) })
      }
      if (method === 'POST') {
        if (!can('ScreeningOrder')) return problem(route, 403, 'Forbidden')
        if (body.kind === 'BackgroundCheck' && !body.authorizationOnFile)
          return problem(route, 422, 'Validation failed', { AuthorizationOnFile: ['A background check needs the clinician\u2019s signed disclosure and authorization on file first.'] })
        if (scenario.screeningOrders.some((o) => o.clinicianId === body.clinicianId && o.kind === body.kind && o.status !== 'Complete' && o.status !== 'Cancelled'))
          return problem(route, 409, 'An order of that kind is already open for this clinician.')
        const row = {
          screeningOrderId: `so-${scenario.seq++}`, clinicianId: body.clinicianId, kind: body.kind, vendor: 'Checkr', package: body.package ?? (body.kind === 'DrugScreen' ? '10-panel' : 'Standard'),
          status: 'Ordered', outcome: null, note: null, orderedTimestamp: `${TODAY}T10:00:00`, completedTimestamp: null, credentialId: null, vendorReference: `SIM-${scenario.seq}`, polls: 0,
        }
        scenario.screeningOrders.push(row)
        return json(route, view(row))
      }
      if (method === 'PUT' && segments[2] === 'cancel') {
        const o = scenario.screeningOrders.find((x) => x.screeningOrderId === segments[1])
        if (!o) return problem(route, 404, 'Not found')
        o.status = 'Cancelled'
        return json(route, view(o))
      }
    }


    // ---- signatures, checklists and attestations ----
    if (path === 'signature/fcra-disclosure') {
      if (method === 'GET')
        return json(route, { title: 'Disclosure regarding background check', text: 'A consumer report may be obtained about you for employment purposes.', consentText: 'I have read the disclosure and authorize a background check.', version: 1, signature: scenario.fcraSignature })
      if (method === 'POST') {
        if (!isClinician) return problem(route, 403, 'Forbidden')
        if (String(body.typedName ?? '').trim().length < 2) return problem(route, 422, 'Validation failed', { TypedName: ['Type your full name to sign.'] })
        scenario.fcraSignature = { signatureId: `sig-${scenario.seq++}`, typedName: String(body.typedName).trim(), signedTimestamp: `${TODAY}T10:00:00`, entityType: 'FcraDisclosure' }
        return json(route, scenario.fcraSignature)
      }
    }
    if (segments[0] === 'partner-key') {
      if (!can('IntegrationView')) return problem(route, 403, 'Forbidden')
      if (method === 'GET') return json(route, { items: scenario.partnerKeys })
      if (!can('IntegrationManage')) return problem(route, 403, 'Forbidden')
      if (method === 'POST') {
        if (String(body.name ?? '').trim().length < 2) return problem(route, 422, 'Validation failed', { Name: ['Give the key a name so you can tell who holds it.'] })
        const key = `cvk_${'a1b2c3d4e5'.repeat(4)}${scenario.seq++}`
        const details = { partnerApiKeyId: `pk-${scenario.seq++}`, name: String(body.name).trim(), keyPrefix: key.slice(0, 8), createdTimestamp: `${TODAY}T10:00:00`, lastUsedTimestamp: null, revokedTimestamp: null }
        scenario.partnerKeys.unshift(details)
        return json(route, { details, key })
      }
      const row = scenario.partnerKeys.find((k) => k.partnerApiKeyId === segments[1])
      if (!row) return problem(route, 404, 'Not found')
      row.revokedTimestamp = `${TODAY}T10:05:00`
      return json(route, row)
    }
    if (segments[0] === 'integration') {
      if (!can('IntegrationView')) return problem(route, 403, 'Forbidden')
      if (segments[1] === 'hirehub' && segments[2] === 'push' && method === 'POST') {
        if (!can('IntegrationManage')) return problem(route, 403, 'Forbidden')
        scenario.hirehubPushes += scenario.clinicians.length
        return json(route, { pushed: scenario.clinicians.length, failed: 0, skipped: 0 })
      }
      if (segments[1] === 'clinician') {
        return json(route, { clinicianId: segments[2], inHirehub: scenario.hirehubPushes > 0, standing: scenario.hirehubPushes > 0 ? 'Verified' : null, lastPushedTimestamp: scenario.hirehubPushes > 0 ? `${TODAY}T10:00:00` : null })
      }
      return json(route, {
        cards: [
          { service: 'HireHub', connected: true, lastActivityTimestamp: scenario.hirehubPushes > 0 ? `${TODAY}T10:00:00` : null, itemsLast7Days: scenario.hirehubPushes, failuresLast7Days: scenario.hirehubFailure ? 1 : 0,
            recentErrors: scenario.hirehubFailure ? [{ occurredTimestamp: `${TODAY}T09:00:00`, message: scenario.hirehubFailure }] : [] },
          { service: 'JobBoard', connected: true, lastActivityTimestamp: `${TODAY}T09:30:00`, itemsLast7Days: 14, failuresLast7Days: 0, recentErrors: [] },
          { service: 'Vms', connected: true, lastActivityTimestamp: `${TODAY}T08:15:00`, itemsLast7Days: 3, failuresLast7Days: 0, recentErrors: [] },
        ],
      })
    }
    if (segments[0] === 'checklist') {
      const own = (c: Json) => !isClinician || c.clinicianId === 'c-dana'
      const summary = (c: Json) => ({ ...c, sections: null, answers: null })
      if (segments[1] === 'template' && method === 'GET') return json(route, { items: scenario.checklistTemplates })
      if (!segments[1] && method === 'GET')
        return json(route, { items: scenario.checklists.filter((c) => c.clinicianId === url.searchParams.get('ClinicianId')).map((c) => summary(c)) })
      if (!segments[1] && method === 'POST') {
        if (!can('ChecklistAssign')) return problem(route, 403, 'Forbidden')
        const template = scenario.checklistTemplates.find((t) => t.checklistTemplateId === body.checklistTemplateId)
        if (!template) return problem(route, 404, 'Not found')
        if (scenario.checklists.some((c) => c.clinicianId === body.clinicianId && c.templateName === template.name && ['Sent', 'InProgress', 'Submitted'].includes(c.status as string)))
          return problem(route, 409, 'That checklist is already with this clinician.')
        const row = { checklistAssignmentId: `cl-${scenario.seq++}`, clinicianId: body.clinicianId, templateName: template.name, templateVersion: 1, status: 'Sent', itemCount: template.itemCount, answeredCount: 0,
          assignedTimestamp: `${TODAY}T10:00:00`, submittedTimestamp: null, reviewedTimestamp: null, reviewNote: null, credentialId: null, signatureId: null, sections: template.sections, answers: [] }
        scenario.checklists.push(row)
        return json(route, row)
      }
      const row = scenario.checklists.find((c) => c.checklistAssignmentId === segments[1])
      if (!row || !own(row)) return problem(route, row ? 403 : 404, row ? 'Forbidden' : 'Not found')
      if (!segments[2] && method === 'GET') return json(route, row)
      if (segments[2] === 'answers' && method === 'PUT') {
        if (!isClinician) return problem(route, 403, 'Forbidden')
        const answers = (row.answers as Json[]).filter((a) => !(body.answers as Json[]).some((n) => n.itemKey === a.itemKey))
        row.answers = [...answers, ...(body.answers as Json[])]
        row.answeredCount = (row.answers as Json[]).length
        row.status = 'InProgress'
        return json(route, row)
      }
      if (segments[2] === 'submission' && method === 'POST') {
        if (!isClinician) return problem(route, 403, 'Forbidden')
        if ((row.answeredCount as number) < (row.itemCount as number)) return problem(route, 422, 'Validation failed', { ChecklistAssignmentId: ['Rate every skill before you sign.'] })
        Object.assign(row, { status: 'Submitted', submittedTimestamp: `${TODAY}T10:05:00`, signatureId: `sig-${scenario.seq++}`, reviewNote: null })
        return json(route, row)
      }
      if (segments[2] === 'review' && method === 'POST') {
        if (!can('ChecklistReview')) return problem(route, 403, 'Forbidden')
        if (!body.accepted) {
          if (!String(body.note ?? '').trim()) return problem(route, 422, 'Validation failed', { Note: ['Say what to change.'] })
          Object.assign(row, { status: 'InProgress', reviewNote: body.note, submittedTimestamp: null, signatureId: null })
          return json(route, row)
        }
        const credentialId = `k-cl-${scenario.seq++}`
        world.credentials.push({
          credentialId, clinicianId: 'c-dana', clinicianFirstName: 'Dana', clinicianLastName: 'Reyes', type: 'SkillsChecklist', subType: row.templateName as string,
          issuingBody: 'Self-assessment reviewed by the agency', issuingState: null, number: 'CL-0001', issueDate: TODAY, expiryDate: '2027-10-27', status: 'Verified',
          statusTimestamp: `${TODAY}T10:06:00`, daysUntilExpiry: 365, isMultistate: false, compactJurisdiction: null, latestCheckSource: 'ClinicianAttestation', isRestricted: false,
        } as never)
        Object.assign(row, { status: 'Reviewed', reviewedTimestamp: `${TODAY}T10:06:00`, credentialId })
        return json(route, row)
      }
      if (segments[2] === 'pdf') return route.fulfill({ status: 200, contentType: 'application/pdf', body: '%PDF-1.4' })
    }
    if (segments[0] === 'attestation') {
      const standing = (t: Json) => {
        const signed = scenario.attestationSignatures[t.attestationTemplateId as string]
        return { attestationTemplateId: t.attestationTemplateId, name: t.name, body: t.body, version: t.version, standing: signed ? 'Signed' : 'NotSigned',
          signedTimestamp: signed?.signedTimestamp ?? null, expiryDate: signed && t.validityMonths ? '2027-10-27' : null, signatureId: signed?.signatureId ?? null }
      }
      if (segments[1] === 'template') {
        if (method === 'GET') return json(route, { items: scenario.attestationTemplates })
        if (method === 'PUT') {
          if (!can('TemplateEdit')) return problem(route, 403, 'Forbidden')
          if (String(body.body ?? '').trim().length < 20) return problem(route, 422, 'Validation failed', { Body: ['Write the statement the clinician will sign.'] })
          const existing = scenario.attestationTemplates.find((t) => t.attestationTemplateId === body.attestationTemplateId)
          if (existing) {
            if (existing.body !== body.body) {
              existing.version = (existing.version as number) + 1
              delete scenario.attestationSignatures[existing.attestationTemplateId as string]
            }
            Object.assign(existing, { name: body.name, body: body.body, validityMonths: body.validityMonths ?? null, isActive: body.isActive })
            return json(route, existing)
          }
          const row = { attestationTemplateId: `at-${scenario.seq++}`, name: body.name, body: body.body, version: 1, requiresSignature: true, validityMonths: body.validityMonths ?? null, isActive: body.isActive }
          scenario.attestationTemplates.push(row)
          return json(route, row)
        }
      }
      if (!segments[1] && method === 'GET') return json(route, { items: scenario.attestationTemplates.filter((t) => t.isActive).map(standing) })
      if (segments[1] === 'signature' && method === 'POST') {
        if (!isClinician) return problem(route, 403, 'Forbidden')
        const t = scenario.attestationTemplates.find((x) => x.attestationTemplateId === body.attestationTemplateId)
        if (!t) return problem(route, 404, 'Not found')
        scenario.attestationSignatures[t.attestationTemplateId as string] = { signatureId: `sig-${scenario.seq++}`, signedTimestamp: `${TODAY}T10:10:00` }
        return json(route, standing(t))
      }
      if (segments[1] === 'request' && method === 'POST') {
        if (!can('ChecklistAssign')) return problem(route, 403, 'Forbidden')
        const t = scenario.attestationTemplates.find((x) => x.attestationTemplateId === body.attestationTemplateId)
        return json(route, standing(t as Json))
      }
    }

    // ---- messaging ----
    if (segments[0] === 'message' && segments[1] === 'counts' && method === 'GET') {
      const by: Record<string, number> = {}
      for (const m of scenario.messages) by[m.status as string] = (by[m.status as string] ?? 0) + 1
      return json(route, { byStatus: by })
    }
    if (segments[0] === 'message' && method === 'GET' && segments[1])
      return json(route, scenario.messages.find((m) => m.messageId === segments[1]) ?? null)
    if (segments[0] === 'message' && method === 'GET') {
      if (!can('MessageView')) return problem(route, 403, 'Forbidden')
      let rows = [...scenario.messages]
      const c = url.searchParams.get('ClinicianId')
      if (c) rows = rows.filter((m) => m.clinicianId === c)
      const st = url.searchParams.getAll('StatusFilter')
      if (st.length) rows = rows.filter((m) => st.includes(m.status as string))
      const ch = url.searchParams.get('Channel')
      if (ch) rows = rows.filter((m) => m.channel === ch)
      return json(route, paged(rows.reverse(), url))
    }
    if (segments[0] === 'message' && method === 'POST') {
      if (!can('MessageSend')) return problem(route, 403, 'Forbidden')
      const channels = (body.channels as string[] | undefined)?.length ? (body.channels as string[]) : ['Email']
      const clinician = scenario.clinicians.find((x) => x.clinicianId === body.clinicianId)
      const results = channels.map((channel) => {
        if (channel === 'Sms' && !scenario.smsOptIn)
          return { channel, outcome: 'OptedOut', messageId: null, to: null, reason: 'This clinician has not agreed to texts.' }
        const messageId = `m-new-${scenario.seq++}`
        const bounce = (clinician?.email ?? '').endsWith('@bounce.example')
        scenario.messages.push({
          messageId, channel, kind: body.credentialId ? 'RenewalReminder' : 'Custom', clinicianId: body.clinicianId,
          clinicianName: `${clinician?.firstName} ${clinician?.lastName}`, toAddress: channel === 'Sms' ? '***-***-0142' : clinician?.email,
          subject: (body.subject as string) ?? 'A message from your team', body: (body.body as string) ?? 'Reminder', templateKey: (body.templateKey as string) ?? 'custom',
          status: bounce ? 'Bounced' : 'Delivered', queuedTimestamp: `${TODAY}T10:30:00`, sendAfterTimestamp: `${TODAY}T10:30:00`,
          sentTimestamp: `${TODAY}T10:30:05`, deliveredTimestamp: bounce ? null : `${TODAY}T10:30:12`, error: bounce ? 'The address does not accept mail.' : null,
          segments: 1, relatedEntityType: null, relatedEntityId: null,
        })
        return { channel, outcome: 'Queued', messageId, to: clinician?.email ?? null, reason: null }
      })
      return json(route, { channels: results })
    }
    if (segments[0] === 'message-template') {
      if (method === 'GET') return json(route, { items: scenario.templates })
      if (!can('TemplateEdit')) return problem(route, 403, 'Forbidden')
      if (method === 'PUT') {
        const t = scenario.templates.find((x) => x.templateId === body.templateId)
        if (!t) return problem(route, 404, 'Not found')
        Object.assign(t, { subject: body.subject ?? null, body: body.body, isActive: body.isActive })
        return json(route, t)
      }
      if (method === 'POST') return json(route, { subject: body.subject ?? null, body: String(body.body ?? ''), sent: body.sendToMe === true })
    }
    if (segments[0] === 'clinician' && segments[2] === 'contact-preference') {
      if (method === 'PUT') scenario.smsOptIn = body.smsOptIn === true
      return json(route, {
        clinicianId: segments[1], emailOptIn: true, smsOptIn: scenario.smsOptIn,
        smsOptInTimestamp: scenario.smsOptIn ? `${TODAY}T10:00:00` : null, smsOptOutTimestamp: null,
        phoneMasked: '***-***-0142', hasUsablePhone: true, smsConsentText: 'I agree to receive texts about my credentials.',
      })
    }

    // ---- facilities, requirement sets, assignments ----
    const subTypeOf = (c: Json) => (c.subType as string | null | undefined) ?? (c.credentialId === 'k-2' ? 'BLS' : null)
    const lineName = (i: Json) =>
      `${String(i.credentialType).replace(/([a-z])([A-Z])/g, '$1 $2')}${i.subType ? ` ${i.subType}` : ''}`
    // The Nurse Licensure Compact: a multistate license from one implemented state meets a line that accepts it in another.
    const COMPACT_STATES = ['TX', 'FL']
    const compactMeets = (i: Json, c: Json, facilityState: string) =>
      !!i.acceptsCompactLicense && !!c.isMultistate && COMPACT_STATES.includes(String(c.issuingState)) && COMPACT_STATES.includes(facilityState)
    const assignmentView = (a: Json, checklist: boolean) => {
      const owner = scenario.clinicians.find((c) => c.clinicianId === a.clinicianId)!
      const facility = scenario.facilities.find((f) => f.facilityId === a.facilityId)!
      const set = scenario.requirementSets.find((r) => r.requirementSetId === a.requirementSetId)!
      const rows = ((set.items as Json[]) ?? []).map((i) => {
        const mine = world.credentials.filter((c) => c.clinicianId === a.clinicianId && c.type === i.credentialType)
        const fits = mine.filter(
          (c) =>
            (!i.subType || String(subTypeOf(c) ?? '').toLowerCase() === String(i.subType).toLowerCase()) &&
            (i.credentialType !== 'StateLicense' || c.issuingState === facility.state || compactMeets(i, c, String(facility.state))),
        )
        const c = fits.find((x) => x.status !== 'Expired') ?? fits[0]
        let gap: string | null = null
        let gapText: string | null = null
        if (!c) {
          gap = 'Missing'
          gapText = 'Nothing on file.'
        } else if (c.status === 'Expired') gap = 'Expired'
        else if (c.status === 'Flagged' || c.status === 'Rejected') gap = 'Flagged'
        else if (i.mustBeValidThroughAssignmentEnd && c.expiryDate && String(c.expiryDate) < String(a.endDate)) {
          gap = 'ExpiresBeforeEnd'
          gapText = `Expires ${c.expiryDate}, before the assignment ends.`
        } else if (i.mustBeVerified && c.status === 'Unverified') gap = 'Unverified'
        return {
          requirementItemId: i.requirementItemId, credentialType: i.credentialType, subType: i.subType, name: lineName(i), isOptional: i.isOptional,
          mustBeVerified: i.mustBeVerified, mustBeValidThroughAssignmentEnd: i.mustBeValidThroughAssignmentEnd, notes: i.notes, gap,
          matchNote: c && c.isMultistate && c.issuingState !== facility.state && compactMeets(i, c, String(facility.state)) ? `Multistate (compact) license from ${c.issuingState}` : null,
          credentialId: c?.credentialId ?? null, credentialNumber: c?.number ?? null, credentialStatus: c?.status ?? null, credentialExpiryDate: c?.expiryDate ?? null, gapText,
        }
      })
      const gaps = rows.filter((r) => r.gap && !r.isOptional)
      const readinessStatus = gaps.length === 0 ? 'Ready' : gaps.every((g) => g.gap === 'ExpiresBeforeEnd') ? 'AtRisk' : 'NotReady'
      return {
        ...a,
        clinicianFirstName: owner.firstName, clinicianLastName: owner.lastName, facilityName: facility.name, facilityState: facility.state,
        requirementSetName: set.name, clearedTimestamp: null, readinessStatus, readinessTimestamp: `${TODAY}T09:00:00`, gapCount: gaps.length,
        billRateHourly: can('AssignmentRates') ? a.billRateHourly : null, hoursPerWeek: can('AssignmentRates') ? a.hoursPerWeek : null,
        checklist: checklist ? rows : null,
      }
    }

    if (segments[0] === 'vms' && segments[1] === 'assignment') {
      const a = scenario.assignments.find((x) => x.assignmentId === segments[2])
      if (!a) return problem(route, 404, 'Not found')
      const mine = () => scenario.vmsSubmissions.filter((s) => s.assignmentId === a.assignmentId)
      const facility = scenario.facilities.find((f) => f.facilityId === a.facilityId)!
      if (method === 'POST') {
        if (!can('AssignmentEdit')) return problem(route, 403, 'Forbidden')
        if (assignmentView(a, false).readinessStatus !== 'Ready') return problem(route, 422, 'Validation failed', { AssignmentId: ['Only an assignment that is Ready can be submitted.'] })
        if (mine().some((s) => ['Submitted', 'Accepted'].includes(s.status as string))) return problem(route, 409, 'Already submitted')
        const row = { vmsSubmissionId: `vs-${scenario.seq++}`, assignmentId: a.assignmentId, status: 'Submitted', facilityCode: facility.vmsFacilityCode, reference: `SIM-VMS-${scenario.seq}`, note: null,
          submittedTimestamp: `${TODAY}T10:00:00`, lastCheckedTimestamp: null, history: [{ status: 'Submitted', at: `${TODAY}T10:00:00`, note: null }], reads: 0 }
        scenario.vmsSubmissions.unshift(row)
        return json(route, row)
      }
      // The facility's system answers on the second read, as the demonstration one does after about 30 seconds.
      for (const s of mine()) {
        if (s.status === 'Submitted' && ((s.reads as number)++) >= 1) {
          const needs = facility.vmsFacilityCode === 'VMS-LAKE-02'
          s.status = needs ? 'NeedsInfo' : 'Accepted'
          s.note = needs ? 'The facility asks for a TB questionnaire signed this year.' : null
          ;(s.history as Json[]).push({ status: s.status, at: `${TODAY}T10:00:40`, note: s.note })
        }
      }
      return json(route, { items: mine() })
    }
    if (segments[0] === 'report' && method === 'GET') {
      if (!can('ReportExport')) return problem(route, 403, 'Forbidden')
      // The client capitalises query keys, as ASP.NET binds them case-insensitively.
      const format = [...url.searchParams.entries()].find(([k]) => k.toLowerCase() === 'format')?.[1] ?? 'Pdf'
      scenario.exports.unshift({
        exportId: `x-${scenario.exports.length + 1}`, reportKey: segments[1], format, fileName: `${segments[1]}-${TODAY}.${format === 'Csv' ? 'csv' : 'pdf'}`, parameters: null,
        rowCount: format === 'Csv' ? 3 : null, byteCount: 100, fileSha256: 'ab12'.repeat(16), staffUserId: 's-1', staffName: 'Test Staff', exportedTimestamp: `${TODAY}T12:00:00`,
      })
      return route.fulfill(format === 'Csv'
        ? { status: 200, contentType: 'text/csv', body: '"a","b"\n"1","2"\n' }
        : { status: 200, contentType: 'application/pdf', body: '%PDF-1.4 report' })
    }
    if (path === 'report-export' && method === 'GET') {
      if (!can('StaffView')) return problem(route, 403, 'Forbidden')
      return json(route, { items: scenario.exports, totalItems: scenario.exports.length, pageNumber: 1, pageSize: 15, search: null, order: null })
    }

    if (segments[0] === 'clinician' && segments[2] === 'file' && method === 'GET') {
      if (!can('ReportExport')) return problem(route, 403, 'Forbidden')
      const owner = scenario.clinicians.find((c) => c.clinicianId === segments[1])
      if (!owner) return problem(route, 404, 'Not found')
      const daysAgo = Number(url.searchParams.get('DaysAgo') ?? url.searchParams.get('daysAgo') ?? 0)
      const day = new Date(`${TODAY}T00:00:00Z`)
      day.setUTCDate(day.getUTCDate() - daysAgo)
      const asOf = day.toISOString().slice(0, 10)
      scenario.log.push({ method: 'GET', path: `clinician/${segments[1]}/file-as-of`, query: asOf })
      const rows = world.credentials.filter((c) => c.clinicianId === segments[1])
      return json(route, {
        asOf, clinicianId: owner.clinicianId, clinicianName: `${owner.firstName} ${owner.lastName}`, npi: null, profession: null,
        credentials: rows.map((c) => ({
          credentialId: c.credentialId, type: c.type, subType: subTypeOf(c) ?? null, issuingBody: c.issuingBody, issuingState: c.issuingState, number: c.number,
          issueDate: c.issueDate, expiryDate: c.expiryDate, status: c.status, detailsFromHistory: true, verifications: [], documents: [],
        })),
        exclusionChecks: [], references: [],
      })
    }

    if (segments[0] === 'insight') {
      if (!can('InsightsView')) return problem(route, 403, 'Forbidden')
      const days = Number(url.searchParams.get('Days') ?? 30)
      const brand = url.searchParams.get('BrandId')
      if (segments[1] === 'trend') {
        const key = url.searchParams.get('Key') ?? ''
        const weeks = Number(url.searchParams.get('Weeks') ?? 12)
        const base = key === 'queue.age.median_hours' ? 30 : 60
        const points = Array.from({ length: weeks }, (_, i) => {
          const d = new Date(`${TODAY}T00:00:00Z`)
          d.setUTCDate(d.getUTCDate() - (weeks - 1 - i) * 7)
          return { date: d.toISOString().slice(0, 10), value: base + i }
        })
        return json(route, { key, brandId: brand, points })
      }
      if (segments[1] === 'at-risk') {
        const rows = scenario.assignments
          .map((a) => assignmentView(a, false))
          .filter((v) => v.readinessStatus !== 'Ready' && (!brand || scenario.clinicians.find((c) => c.clinicianId === v.clinicianId)?.brandId === brand))
          .map((v) => ({
            assignmentId: v.assignmentId, clinicianId: v.clinicianId, clinicianName: `${v.clinicianFirstName} ${v.clinicianLastName}`, facilityName: v.facilityName,
            startDate: v.startDate, endDate: v.endDate, readinessStatus: v.readinessStatus, reason: v.readinessStatus === 'AtRisk' ? 'A license lapses first' : 'Missing items',
            lapsesOn: null, amountAtRisk: can('AssignmentRates') && v.billRateHourly ? Number(v.billRateHourly) * Number(v.hoursPerWeek ?? 0) * 12 : null,
          }))
        return json(route, { items: rows })
      }
      const metric = (key: string, label: string, unit: string, value: number | null, previous: number | null, good: string, link: string) => ({
        key, label, unit, value, previousValue: previous, goodDirection: good, linkPath: link,
      })
      const metrics = [
        metric('readiness.rate', 'Ready to work', 'percent', 50, 40, 'Up', '/staff/assignments'),
        metric('clinicians.cleared.rate', 'Clinicians fully cleared', 'percent', 80, 80, 'Up', '/staff/clinicians'),
        metric('time_to_clear.median_days', 'Median time to clear', 'days', 4.5, 6, 'Down', '/staff/clinicians'),
        metric('revenue_at_risk', 'Revenue at risk', 'dollars', 42500, 30000, 'Down', '/staff/assignments?show=notReady'),
        metric('revenue_protected', 'Revenue protected', 'dollars', 18000, null, 'Up', '/staff/assignments'),
        metric('queue.pending', 'Waiting for verification', 'count', 3, 5, 'Down', '/staff/verification'),
        metric('alerts.open', 'Open alerts', 'count', 4, 4, 'Down', '/staff/alerts'),
      ]
      return json(route, {
        days, from: '2026-09-25', to: TODAY, brandId: brand, metrics,
        sources: [{ source: 'State board lookup', count: 14 }, { source: 'Manual review', count: 6 }],
        readinessByBrand: BRANDS.map((b, i) => ({ brandId: b.brandId, brandName: b.name, ready: i + 1, total: i + 3 })),
        timeToClearByWeek: [
          { weekStart: '2026-10-05', medianDays: 6, count: 3 },
          { weekStart: '2026-10-12', medianDays: 5, count: 4 },
          { weekStart: '2026-10-19', medianDays: null, count: 0 },
        ],
      })
    }

    if (segments[0] === 'facility') {
      if (method === 'GET' && segments[1]) {
        const f = scenario.facilities.find((x) => x.facilityId === segments[1])
        return f ? json(route, { ...f, requirementSetCount: scenario.requirementSets.filter((r) => r.facilityId === f.facilityId).length }) : problem(route, 404, 'Not found')
      }
      if (method === 'GET')
        return json(route, paged(scenario.facilities.map((f) => ({ ...f, requirementSetCount: scenario.requirementSets.filter((r) => r.facilityId === f.facilityId).length })), url))
      if (!can('FacilityEdit')) return problem(route, 403, 'Forbidden')
      if (!String(body.name ?? '').trim()) return problem(route, 422, 'Validation failed', { Name: ['Enter the facility name.'] })
      if (method === 'POST') {
        const f = { facilityId: `f-new-${scenario.seq++}`, isActive: true, ...body }
        scenario.facilities.push(f)
        return json(route, { ...f, requirementSetCount: 0 }, 201)
      }
      const f = scenario.facilities.find((x) => x.facilityId === body.facilityId)
      if (!f) return problem(route, 404, 'Not found')
      Object.assign(f, body)
      return json(route, { ...f, requirementSetCount: scenario.requirementSets.filter((r) => r.facilityId === f.facilityId).length })
    }

    if (segments[0] === 'requirement-set') {
      const withNames = (items: Json[] | null | undefined) =>
        (items ?? []).map((i, n) => ({ ...i, requirementItemId: i.requirementItemId ?? `ri-new-${scenario.seq++}`, sortOrder: n }))
      if (method === 'GET' && segments[1]) {
        const r = scenario.requirementSets.find((x) => x.requirementSetId === segments[1])
        return r ? json(route, r) : problem(route, 404, 'Not found')
      }
      if (method === 'GET') {
        let rows = [...scenario.requirementSets]
        const facilityId = url.searchParams.get('FacilityId')
        if (facilityId) rows = rows.filter((r) => r.facilityId === facilityId)
        const lib = url.searchParams.get('LibraryFilter')
        if (lib) rows = rows.filter((r) => String(r.isLibrary) === lib)
        return json(route, paged(rows, url))
      }
      if (!can('FacilityEdit')) return problem(route, 403, 'Forbidden')
      if (!String(body.name ?? '').trim()) return problem(route, 422, 'Validation failed', { Name: ['Enter a name for the set.'] })
      if (method === 'POST') {
        const facility = scenario.facilities.find((f) => f.facilityId === body.facilityId)
        const row = {
          requirementSetId: `rs-new-${scenario.seq++}`, facilityId: body.facilityId, facilityName: facility?.name ?? null, name: body.name, profession: body.profession ?? null,
          unit: body.unit ?? null, isActive: true, isLibrary: false, items: withNames(body.items as Json[]),
        }
        scenario.requirementSets.push(row)
        return json(route, row, 201)
      }
      const r = scenario.requirementSets.find((x) => x.requirementSetId === body.requirementSetId)
      if (!r) return problem(route, 404, 'Not found')
      Object.assign(r, { name: body.name, profession: body.profession ?? null, unit: body.unit ?? null, isActive: body.isActive, items: withNames(body.items as Json[]) })
      return json(route, r)
    }

    if (segments[0] === 'assignment') {
      if (isClinician && method !== 'GET') return problem(route, 403, 'Forbidden')
      if (method === 'GET' && segments[1]) {
        const a = scenario.assignments.find((x) => x.assignmentId === segments[1])
        return a ? json(route, assignmentView(a, true)) : problem(route, 404, 'Not found')
      }
      if (method === 'GET') {
        let rows = scenario.assignments.filter((a) => !isClinician || a.clinicianId === 'c-dana')
        const who = url.searchParams.get('ClinicianId')
        if (who) rows = rows.filter((a) => a.clinicianId === who)
        const where = url.searchParams.get('FacilityId')
        if (where) rows = rows.filter((a) => a.facilityId === where)
        const statuses = url.searchParams.getAll('StatusFilter')
        if (statuses.length) rows = rows.filter((a) => statuses.includes(a.status as string))
        const within = url.searchParams.get('StartsWithinDays')
        if (within) rows = rows.filter((a) => (daysFrom(a.startDate as string) ?? 999) <= Number(within))
        const checklist = url.searchParams.get('IncludeChecklist') === 'true'
        let views = rows.map((a) => assignmentView(a, checklist))
        const readiness = url.searchParams.getAll('ReadinessFilter')
        if (readiness.length) views = views.filter((v) => readiness.includes(v.readinessStatus))
        views.sort((a, b) => String(a.startDate).localeCompare(String(b.startDate)) * (url.searchParams.get('Order')?.endsWith('desc') ? -1 : 1))
        return json(route, paged(views, url))
      }
      if (!can('AssignmentEdit') && !(method === 'POST' && segments[2] === 'packet' && can('PacketCreate'))) return problem(route, 403, 'Forbidden')
      if (method === 'POST' && segments[2] === 'request-missing') {
        const a = scenario.assignments.find((x) => x.assignmentId === segments[1])
        if (!a) return problem(route, 404, 'Not found')
        const owner = scenario.clinicians.find((c) => c.clinicianId === a.clinicianId)
        const messageId = `m-new-${scenario.seq++}`
        scenario.messages.push({
          messageId, channel: 'Email', kind: 'MissingItemsRequest', clinicianId: a.clinicianId, clinicianName: `${owner?.firstName} ${owner?.lastName}`, toAddress: owner?.email,
          subject: 'What you still need for your assignment', body: 'These items are still needed. [private link, not stored]', templateKey: 'missing-items', status: 'Delivered',
          queuedTimestamp: `${TODAY}T10:30:00`, sendAfterTimestamp: `${TODAY}T10:30:00`, sentTimestamp: `${TODAY}T10:30:05`, deliveredTimestamp: `${TODAY}T10:30:12`, error: null, segments: 1,
          relatedEntityType: 'Assignment', relatedEntityId: a.assignmentId,
        })
        return json(route, { channels: [{ channel: 'Email', outcome: 'Queued', messageId, to: owner?.email ?? null, reason: null }] }, 201)
      }
      if (method === 'POST' && segments[2] === 'packet') {
        const a = scenario.assignments.find((x) => x.assignmentId === segments[1])
        if (!a) return problem(route, 404, 'Not found')
        const ids = ((assignmentView(a, true).checklist ?? []) as Json[]).map((i) => i.credentialId).filter(Boolean) as string[]
        const id = `p-${world.seq++}`
        const token = `asg${world.seq}abcdefghijklmnopqrstu`
        const packet = { packetId: id, clinicianId: a.clinicianId, title: 'Assignment packet', recipientNote: null, createdTimestamp: `${TODAY}T10:50:00`, expiresTimestamp: '2026-11-07T10:50:00', revokedTimestamp: null as string | null, isClosed: false, itemCount: ids.length, viewCount: 0, lastViewedTimestamp: null, credentialIds: ids, includeEvidence: body.includeEvidence === true, token }
        world.packets.push(packet)
        const shown: Json = { ...packet }
        delete shown.token
        delete shown.credentialIds
        delete shown.includeEvidence
        return json(route, { packet: shown, token }, 201)
      }
      if (method === 'POST') {
        if (!body.clinicianId || !body.facilityId) return problem(route, 422, 'Validation failed', { ClinicianId: ['Choose a clinician.'] })
        if (!body.requirementSetId) return problem(route, 422, 'Validation failed', { RequirementSetId: ['Choose a requirement set.'] })
        if (String(body.endDate) < String(body.startDate)) return problem(route, 422, 'Validation failed', { EndDate: ['The end date cannot be before the start date.'] })
        const row = { assignmentId: `as-new-${scenario.seq++}`, status: 'Pending', billRateHourly: null, hoursPerWeek: null, unit: null, ...body }
        scenario.assignments.push(row)
        return json(route, assignmentView(row, true), 201)
      }
      const a = scenario.assignments.find((x) => x.assignmentId === body.assignmentId)
      if (!a) return problem(route, 404, 'Not found')
      Object.assign(a, body)
      return json(route, assignmentView(a, true))
    }

    // ---- clinicians ----
    if (segments[0] === 'clinician') {
      const withDefaults = (c: ClinicianRow) => ({
        phone: null,
        isActive: true,
        hasLogin: true,
        createdTimestamp: '2026-09-01T09:00:00',
        ...c,
      })
      if (method === 'GET' && segments[1] === 'me')
        return json(route, withDefaults(scenario.clinicians[0]))
      if (method === 'GET' && segments[1]) {
        const c = scenario.clinicians.find((x) => x.clinicianId === segments[1])
        return c ? json(route, withDefaults(c)) : problem(route, 404, 'Not found')
      }
      if (method === 'GET') {
        const search = (url.searchParams.get('Search') ?? '').toLowerCase()
        const brands = url.searchParams.getAll('BrandFilter')
        const ordered = [...scenario.clinicians].sort((a, b) =>
          String(a.lastName).localeCompare(String(b.lastName)),
        )
        const rows = ordered.filter(
          (c) =>
            (!search ||
              `${c.firstName} ${c.lastName} ${c.email} ${c.npi ?? ''}`
                .toLowerCase()
                .includes(search)) &&
            (!brands.length || brands.includes(c.brandId)),
        )
        const pageNumber = Number(url.searchParams.get('PageNumber') ?? '1')
        if (pageNumber < 1)
          return problem(route, 422, 'Validation failed', {
            PageNumber: ['Page number must be at least 1.'],
          })
        return json(route, paged(rows.map(withDefaults), url))
      }
      if (method === 'POST') {
        if (!can('ClinicianEdit')) return problem(route, 403, 'Forbidden')
        const errors: Record<string, string[]> = {}
        if (!String(body.email ?? '').includes('@')) errors.Email = ['Enter a valid email address.']
        if (body.npi && !/^\d{10}$/.test(String(body.npi)))
          errors.Npi = ['An NPI is exactly 10 digits.']
        if (Object.keys(errors).length) return problem(route, 422, 'Validation failed', errors)
        if (
          scenario.clinicians.some(
            (c) => c.email.toLowerCase() === String(body.email).toLowerCase(),
          )
        )
          return problem(route, 409, 'A clinician with that email already exists.')
        const brand = BRANDS.find((b) => b.brandId === body.brandId) ?? BRANDS[0]
        const row: ClinicianRow = {
          clinicianId: `c-new-${scenario.seq++}`,
          npi: (body.npi as string) ?? null,
          firstName: (body.firstName as string) ?? null,
          lastName: (body.lastName as string) ?? null,
          profession: (body.profession as string) ?? null,
          email: String(body.email),
          brandId: brand.brandId,
          brand: brand.name,
        }
        scenario.clinicians.push(row)
        return json(route, withDefaults(row))
      }
    }

    // ---- credentials ----
    if (
      segments[0] === 'credential' &&
      segments.length === 1 &&
      (method === 'POST' || method === 'PUT')
    ) {
      if (!isClinician && !can('CredentialEdit')) return problem(route, 403, 'Forbidden')
      const errors: Record<string, string[]> = {}
      if (method === 'POST' && body.type === 'StateLicense' && !body.issuingState)
        errors.IssuingState = ['A state license needs the issuing state.']
      if (body.issuingState && !/^[A-Z]{2}$/.test(String(body.issuingState)))
        errors.IssuingState = ['Use the two-letter state code.']
      if (body.issueDate && body.expiryDate && String(body.expiryDate) < String(body.issueDate))
        errors.ExpiryDate = ['The expiry date cannot be before the issue date.']
      if (Object.keys(errors).length) return problem(route, 422, 'Validation failed', errors)
      if (method === 'POST') {
        const owner = scenario.clinicians.find((c) => c.clinicianId === body.clinicianId)
        const expiry = (body.expiryDate as string) ?? null
        const row = {
          credentialId: `k-new-${scenario.seq++}`,
          clinicianId: body.clinicianId as string,
          clinicianFirstName: owner?.firstName ?? '',
          clinicianLastName: owner?.lastName ?? '',
          type: body.type,
          subType: body.subType ?? null,
          issuingBody: body.issuingBody ?? null,
          issuingState: body.issuingState ?? null,
          isMultistate: !!body.isMultistate,
          compactJurisdiction: body.isMultistate ? (body.issuingState ?? null) : null,
          latestCheckSource: null,
          number: body.number ?? null,
          issueDate: body.issueDate ?? null,
          expiryDate: expiry,
          status: 'Unverified',
          statusTimestamp: `${TODAY}T10:00:00`,
          daysUntilExpiry: daysFrom(expiry),
          result: body.result ?? 'Unknown',
          resultDate: body.resultDate ?? null,
          isRestricted: false,
        }
        world.credentials.push(row as never)
        return json(route, row)
      }
      const c = world.find(String(body.credentialId))
      if (!c) return problem(route, 404, 'Not found')
      Object.assign(c, {
        subType: body.subType ?? null,
        issuingBody: body.issuingBody ?? null,
        issuingState: body.issuingState ?? null,
        isMultistate: !!body.isMultistate,
        compactJurisdiction: body.isMultistate ? (body.issuingState ?? null) : null,
        number: body.number ?? null,
        issueDate: body.issueDate ?? null,
        expiryDate: body.expiryDate ?? null,
        daysUntilExpiry: daysFrom((body.expiryDate as string) ?? null),
      })
      return json(route, c)
    }
    if (segments[0] === 'credential' && segments.length === 2 && method === 'DELETE') {
      if (!can('CredentialDelete')) return problem(route, 403, 'Forbidden')
      const index = world.credentials.findIndex((c) => c.credentialId === segments[1])
      if (index < 0) return problem(route, 404, 'Not found')
      world.credentials.splice(index, 1)
      return route.fulfill({ status: 204 })
    }

    // ---- documents ----
    if (segments[0] === 'credential-document') {
      if (method === 'GET' && segments[1] === 'clinician')
        return json(route, { items: scenario.docs.filter((d) => d.clinicianId === segments[2]) })
      if (segments[2] === 'extraction') {
        const read = scenario.extractions[segments[1]]
        if (!read) return problem(route, 404, 'Not found')
        if (method === 'GET') return json(route, { credentialDocumentId: segments[1], ...read })
        if (segments[3] === 'dismissal') {
          read.status = 'Dismissed'
          return json(route, { credentialDocumentId: segments[1], ...read })
        }
        if (segments[3] === 'acceptance') {
          const credentialId = `k-ex-${scenario.seq++}`
          const owner = scenario.docs.find((d) => d.credentialDocumentId === segments[1])
          world.credentials.push({
            credentialId, clinicianId: owner?.clinicianId ?? 'c-dana', clinicianFirstName: 'Dana', clinicianLastName: 'Reyes', type: body.type as string, subType: (body.subType as string) ?? null,
            issuingBody: (body.issuingBody as string) ?? null, issuingState: (body.issuingState as string) ?? null, number: (body.number as string) ?? null, issueDate: (body.issueDate as string) ?? null,
            expiryDate: (body.expiryDate as string) ?? null, status: 'Unverified', statusTimestamp: `${TODAY}T10:21:00`, daysUntilExpiry: 300, isMultistate: false, compactJurisdiction: null, latestCheckSource: null, isRestricted: false,
          } as never)
          if (owner) owner.credentialId = credentialId
          read.status = 'Accepted'
          read.credentialId = credentialId
          return json(route, { credentialDocumentId: segments[1], ...read })
        }
      }
      if (method === 'GET' && segments[2] === 'content') {
        const d = scenario.docs.find((x) => x.credentialDocumentId === segments[1])
        if (!d) return problem(route, 404, 'Not found')
        return route.fulfill({
          status: 200,
          contentType: d.contentType,
          headers: { 'content-disposition': `attachment; filename="${d.fileName}"` },
          body: 'file-bytes',
        })
      }
      if (method === 'POST') {
        if (!isClinician && !can('DocumentUpload')) return problem(route, 403, 'Forbidden')
        const buffer = request.postDataBuffer()
        const text = buffer ? buffer.toString('latin1') : ''
        const fileName = /filename="([^"]+)"/.exec(text)?.[1] ?? 'upload.bin'
        const clinicianId = /name="clinicianId"\r\n\r\n([^\r]+)/.exec(text)?.[1] ?? 'c-dana'
        if (!/\.(pdf|png|jpe?g|webp)$/i.test(fileName))
          return problem(route, 415, 'Only PDF, PNG, JPEG or WebP files are accepted.')
        if ((buffer?.length ?? 0) > 5_000_000)
          return problem(route, 413, 'That file is larger than the 5 MB limit.')
        const doc: Doc = {
          credentialDocumentId: `d-new-${scenario.seq++}`,
          clinicianId,
          credentialId: null,
          fileName,
          contentType: fileName.endsWith('.pdf') ? 'application/pdf' : 'image/png',
          sizeBytes: buffer?.length ?? 0,
          uploadedTimestamp: `${TODAY}T10:20:00`,
        }
        scenario.docs.push(doc)
        scenario.extractions[doc.credentialDocumentId] = readFileName(fileName)
        return json(route, { ...doc })
      }
      if (method === 'DELETE') {
        if (!can('DocumentDelete')) return problem(route, 403, 'Forbidden')
        scenario.docs = scenario.docs.filter((d) => d.credentialDocumentId !== segments[1])
        return route.fulfill({ status: 204 })
      }
    }

    // ---- verification, exclusion ----
    if (method === 'POST' && segments[0] === 'verification' && segments[3] === 'automatic') {
      if (!can('VerificationPerform')) return problem(route, 403, 'Forbidden')
      return json(route, scenario.automatic)
    }
    if (segments[0] === 'exclusion-check') {
      if (method === 'GET' && segments[1] === 'clinician')
        return json(route, { items: scenario.exclusions[segments[2]] ?? [] })
      if (method === 'POST' && segments[3] === 'run') {
        if (!can('ExclusionRun')) return problem(route, 403, 'Forbidden')
        const id = segments[2]
        if (scenario.exclusionUnavailable)
          return json(route, {
            clinicianId: id,
            unavailable: true,
            anyListed: false,
            needsManualReview: true,
            checks: [],
          })
        const outcome = scenario.exclusionListed ? 'Listed' : 'Clear'
        const checks = ['OIG LEIE', 'SAM.gov'].map((listName) => ({
          exclusionCheckId: `x-${scenario.seq++}`,
          clinicianId: id,
          listName,
          source: 'NpiDataExclusion',
          outcome,
          checkedTimestamp: `${TODAY}T10:40:00`,
          detail: null,
        }))
        scenario.exclusions[id] = [...checks, ...(scenario.exclusions[id] ?? [])]
        return json(route, {
          clinicianId: id,
          unavailable: false,
          anyListed: outcome === 'Listed',
          needsManualReview: false,
          checks,
        })
      }
      if (method === 'POST' && segments[1] === 'manual') {
        if (!can('VerificationPerform')) return problem(route, 403, 'Forbidden')
        if (!body.evidenceDocumentId)
          return problem(route, 422, 'Validation failed', {
            EvidenceDocumentId: ['Evidence is required for a manual result.'],
          })
        const row = {
          exclusionCheckId: `x-${scenario.seq++}`,
          clinicianId: body.clinicianId as string,
          listName: body.listName,
          source: 'Manual',
          outcome: body.outcome,
          checkedTimestamp: `${TODAY}T10:41:00`,
          detail: body.detail ?? null,
        }
        scenario.exclusions[row.clinicianId] = [
          row,
          ...(scenario.exclusions[row.clinicianId] ?? []),
        ]
        return json(route, row)
      }
    }

    // ---- references ----
    if (segments[0] === 'reference') {
      const view = (r: Referee) => ({
        referenceRequestId: r.referenceRequestId,
        clinicianId: r.clinicianId,
        refereeName: r.refereeName,
        refereeEmail: r.refereeEmail,
        status: r.status,
        requestedTimestamp: r.requestedTimestamp,
        expiresTimestamp: r.expiresTimestamp,
        response: r.response,
      })
      if (method === 'GET' && segments[1] === 'clinician')
        return json(route, {
          items: scenario.referees.filter((r) => r.clinicianId === segments[2]).map(view),
        })
      if (method === 'POST' && segments.length === 1) {
        if (!can('ReferenceRequest')) return problem(route, 403, 'Forbidden')
        if (!String(body.refereeEmail ?? '').includes('@'))
          return problem(route, 422, 'Validation failed', {
            RefereeEmail: ['Enter a valid email address.'],
          })
        const r: Referee = {
          referenceRequestId: `r-new-${scenario.seq++}`,
          clinicianId: body.clinicianId as string,
          refereeName: String(body.refereeName),
          refereeEmail: String(body.refereeEmail),
          status: 'Requested',
          requestedTimestamp: `${TODAY}T10:30:00`,
          expiresTimestamp: '2026-11-07T10:30:00',
          token: `ref-${scenario.seq}`,
          response: null,
        }
        scenario.referees.push(r)
        return json(route, view(r))
      }
      if (method === 'PUT' && segments[2] === 'verify') {
        if (!can('ReferenceVerify')) return problem(route, 403, 'Forbidden')
        const r = scenario.referees.find((x) => x.referenceRequestId === segments[1])
        if (!r) return problem(route, 404, 'Not found')
        r.status = 'Verified'
        return json(route, view(r))
      }
    }

    // ---- alert list: honour the sort the page asks for (the original world does not) ----
    if (method === 'GET' && path === 'alert') {
      let rows = [...world.alerts] as Json[]
      if (url.searchParams.get('IncludeAcknowledged') !== 'true')
        rows = rows.filter((a) => !a.acknowledgedTimestamp)
      const types = url.searchParams.getAll('TypeFilter')
      if (types.length) rows = rows.filter((a) => types.includes(a.type as string))
      const order = url.searchParams.get('Order') ?? ''
      if (order.startsWith('raisedTimestamp')) {
        rows.sort(
          (a, b) =>
            String(a.raisedTimestamp).localeCompare(String(b.raisedTimestamp)) *
            (order.endsWith('desc') ? -1 : 1),
        )
      }
      return json(route, paged(rows, url))
    }

    // ---- alerts and packets: the permission decides, not "is this the Admin seat" as the original world assumed ----
    if (method === 'PUT' && segments[0] === 'alert' && !can('AlertAcknowledge'))
      return problem(route, 403, 'Forbidden')
    if (
      method === 'PUT' &&
      segments[0] === 'packet' &&
      segments[2] === 'revoke' &&
      !can('PacketRevoke')
    )
      return problem(route, 403, 'Forbidden')
    const needs =
      method === 'POST' && path === 'verification'
        ? 'VerificationPerform'
        : method === 'POST' && path === 'packet'
          ? 'PacketCreate'
          : null
    if (needs) {
      if (!can(needs)) return problem(route, 403, 'Forbidden')
      // The original world only lets its Admin seat write these; hand it the request as that seat.
      return route.fallback({
        headers: { ...request.headers(), authorization: `Bearer tok-${EMAIL.admin}` },
      })
    }

    return route.fallback()
  })
}

/** Starts a browser context with the API stand-in installed. Pass a `World` to share state between contexts. */
export async function startSession(
  browser: Browser,
  options: {
    world?: World
    scenario?: Scenario
    viewport?: { width: number; height: number }
    colorScheme?: 'light' | 'dark'
  } = {},
): Promise<Session> {
  const world = options.world ?? new World()
  const scenario = options.scenario ?? new Scenario()
  const context = await browser.newContext({
    viewport: options.viewport,
    colorScheme: options.colorScheme,
    acceptDownloads: true,
  })
  await install(context, world, scenario)
  const page = await context.newPage()
  const problems: string[] = []
  page.on('pageerror', (error) => problems.push(`pageerror: ${error.message}`))
  page.on('console', (message) => {
    if (message.type() !== 'error' && message.type() !== 'warning') return
    const text = message.text()
    if (/Failed to load resource/.test(text)) return // the browser's own note about a 4xx/5xx the page handled
    if (/Couldn't load preload assets/.test(text)) return // the stubbed Google Fonts stylesheet, not the site
    if (/React Router Future Flag Warning/.test(text)) return // one known notice, recorded in e2e/FINDINGS.md
    problems.push(`${message.type()}: ${text}`)
  })
  return { context, page, world, scenario, problems }
}

/** Signs in through the login form. */
export async function login(page: Page, seat: Seat | string, password = PASSWORD) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(seat in EMAIL ? EMAIL[seat as Seat] : seat)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
}

/** Signs in as a seat and waits for its home page. */
export async function signInAs(page: Page, seat: Seat) {
  await login(page, seat)
  await expect(page).toHaveURL(seat === 'clinician' ? /\/me$/ : seat === 'executive' ? /\/staff\/insights$/ : /\/staff$/)
}

/** Fast sign-in for tests that are not about signing in: seed the session token the app reads on load. */
export async function seedSession(context: BrowserContext, seat: Seat) {
  await context.addInitScript((token) => {
    try {
      window.sessionStorage.setItem('credentialvault:token', token)
      // The demo guide would cover the bottom corner of every screen.
      window.localStorage.setItem(
        'credentialvault:demo-guide',
        JSON.stringify({ done: [], open: false }),
      )
    } catch {
      /* ignore */
    }
  }, `tok-${EMAIL[seat]}`)
}

/** Opens a path already signed in as `seat`. */
export async function openAs(
  browser: Browser,
  seat: Seat,
  path: string,
  options: Parameters<typeof startSession>[1] = {},
) {
  const session = await startSession(browser, options)
  await seedSession(session.context, seat)
  await session.page.goto(path)
  return session
}

export const TODAY_DATE = TODAY
export { expect, PASSWORD, World }

/**
 * Dana's story (plan K2): an ICU assignment at the fictional "Lakeview Regional" starting in 19 days with two gaps (her ACLS card
 * expires before the end, and there is no TB test on file), a background check still in progress and an ICU checklist to sign. The
 * facility's system answers "needs info". Opt in per test so the default world, which other specs count on, stays as it is.
 */
export function addLakeviewStory(scenario: Scenario, world: World) {
  scenario.facilities.push({ facilityId: 'f-3', name: 'Lakeview Regional', city: 'Orlando', state: 'FL', vmsKind: 'Generic', vmsFacilityCode: 'VMS-LAKE-02', isActive: true })
  scenario.requirementSets.push({
    requirementSetId: 'rs-lake', facilityId: 'f-3', facilityName: 'Lakeview Regional', name: 'Lakeview Regional ICU RN', profession: 'Registered Nurse', unit: 'ICU', isActive: true, isLibrary: false,
    items: [
      { requirementItemId: 'ri-k1', credentialType: 'StateLicense', subType: null, mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: true, isOptional: false, notes: null, sortOrder: 0 },
      { requirementItemId: 'ri-k2', credentialType: 'LifeSupportCertificate', subType: 'ACLS', mustBeVerified: true, mustBeValidThroughAssignmentEnd: true, acceptsCompactLicense: false, isOptional: false, notes: null, sortOrder: 1 },
      { requirementItemId: 'ri-k3', credentialType: 'TbTest', subType: null, mustBeVerified: true, mustBeValidThroughAssignmentEnd: false, acceptsCompactLicense: false, isOptional: false, notes: 'A test within the past 12 months.', sortOrder: 2 },
    ],
  })
  scenario.assignments.push({ assignmentId: 'as-lake', clinicianId: 'c-dana', facilityId: 'f-3', requirementSetId: 'rs-lake', unit: 'ICU', startDate: '2026-11-12', endDate: '2027-02-10', status: 'Pending', billRateHourly: 102, hoursPerWeek: 36 })
  world.credentials.push({
    credentialId: 'k-lake-acls', clinicianId: 'c-dana', clinicianFirstName: 'Dana', clinicianLastName: 'Reyes', type: 'LifeSupportCertificate', subType: 'ACLS', issuingBody: 'American Heart Association',
    issuingState: null, number: 'ACLS-55120', issueDate: '2024-12-18', expiryDate: '2026-12-18', status: 'Verified', statusTimestamp: '2026-10-01T08:00:00', daysUntilExpiry: 55,
    isMultistate: false, compactJurisdiction: null, latestCheckSource: null,
  } as never)
  scenario.screeningOrders.push({
    screeningOrderId: 'so-lake', clinicianId: 'c-dana', kind: 'BackgroundCheck', vendor: 'Checkr', package: 'Standard', status: 'Ordered', outcome: null, note: null,
    orderedTimestamp: `${TODAY}T08:00:00`, completedTimestamp: null, credentialId: null, vendorReference: 'SIM-LAKE', polls: 1,
  })
  const template = scenario.checklistTemplates.find((t) => t.checklistTemplateId === 'ct-icu')!
  scenario.checklists.push({
    checklistAssignmentId: 'cl-lake', clinicianId: 'c-dana', templateName: template.name, templateVersion: 1, status: 'Sent', itemCount: template.itemCount, answeredCount: 0,
    assignedTimestamp: `${TODAY}T08:05:00`, submittedTimestamp: null, reviewedTimestamp: null, reviewNote: null, credentialId: null, signatureId: null, sections: template.sections, answers: [],
  })
}
