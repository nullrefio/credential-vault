import type { BrowserContext, Route } from '@playwright/test'

/**
 * An in-memory stand-in for the Credential Vault API, installed on a browser context with `installApi`. It follows the shapes in
 * `src/lib/types.ts` and the routes in the controllers, enough to drive every screen. Several contexts can share one `World`, so a
 * "hospital" browser can open a link that a "staff" browser just created.
 */

const PERMISSIONS = {
  viewer: ['ClinicianView', 'CredentialView', 'DocumentView', 'VerificationView', 'ExclusionView', 'AlertView', 'ReferenceView', 'PacketView'],
  admin: [
    'ClinicianView', 'ClinicianEdit', 'ClinicianDelete', 'CredentialView', 'CredentialEdit', 'CredentialDelete', 'DocumentView',
    'DocumentUpload', 'DocumentDelete', 'VerificationView', 'VerificationPerform', 'ExclusionView', 'ExclusionRun', 'AlertView',
    'AlertAcknowledge', 'ReferenceView', 'ReferenceRequest', 'ReferenceVerify', 'PacketView', 'PacketCreate', 'PacketRevoke',
    'StaffView', 'StaffEdit',
  ],
}

export const PASSWORD = 'test-password-1'
export const TODAY = '2026-10-24'

type Json = Record<string, unknown>

interface Cred extends Json {
  credentialId: string
  clinicianId: string
  type: string
  issuingBody: string | null
  issuingState: string | null
  number: string | null
  issueDate: string | null
  expiryDate: string | null
  status: string
  daysUntilExpiry: number | null
  isMultistate?: boolean
  compactJurisdiction?: string | null
  latestCheckSource?: string | null
}

const clinicians = [
  { clinicianId: 'c-dana', npi: '1912345670', firstName: 'Dana', lastName: 'Reyes', profession: 'Registered Nurse', email: 'dana.reyes@example.com', brandId: 'b-1', brand: 'Northline Staffing' },
  { clinicianId: 'c-omar', npi: '1923456781', firstName: 'Omar', lastName: 'Haddad', profession: 'Physician Assistant', email: 'omar.haddad@example.com', brandId: 'b-1', brand: 'Northline Staffing' },
  { clinicianId: 'c-ines', npi: null, firstName: 'Ines', lastName: 'Albrecht', profession: 'Physical Therapist', email: 'ines.albrecht@example.com', brandId: 'b-2', brand: 'Harbor Allied' },
].map((c) => ({ phone: null, isActive: true, hasLogin: true, createdTimestamp: '2026-09-01T09:00:00', ...c }))

function cred(id: string, clinicianId: string, type: string, state: string | null, number: string, expiry: string | null, status: string, days: number | null, body: string | null): Cred {
  return { credentialId: id, clinicianId, clinicianFirstName: '', clinicianLastName: '', type, issuingBody: body, issuingState: state, number, issueDate: '2024-01-15', expiryDate: expiry, status, statusTimestamp: '2026-10-01T08:00:00', daysUntilExpiry: days, isMultistate: false, compactJurisdiction: null, latestCheckSource: null }
}

export class World {
  credentials: Cred[] = [
    { ...cred('k-1', 'c-dana', 'StateLicense', 'TX', 'RN-884213', '2027-06-30', 'Verified', 249, 'Texas Board of Nursing'), isMultistate: true, compactJurisdiction: 'TX', latestCheckSource: 'Nursys' },
    cred('k-2', 'c-dana', 'LifeSupportCertificate', null, 'BLS-77120', '2026-11-12', 'Expiring', 19, 'American Heart Association'),
    cred('k-3', 'c-dana', 'StateLicense', 'FL', 'RN-9921307', '2026-09-30', 'Expired', -24, 'Florida Board of Nursing'),
    cred('k-4', 'c-omar', 'StateLicense', 'CA', 'PA-100442', '2027-03-31', 'Unverified', 158, 'Physician Assistant Board'),
    cred('k-5', 'c-omar', 'BoardCertification', null, 'NCCPA-55871', '2028-12-31', 'Verified', 799, 'NCCPA'),
    cred('k-6', 'c-ines', 'StateLicense', 'WA', 'PT-60918', '2026-12-01', 'Flagged', 38, 'Washington Dept. of Health'),
  ].map((c) => {
    const owner = clinicians.find((x) => x.clinicianId === c.clinicianId)!
    return { ...c, clinicianFirstName: owner.firstName, clinicianLastName: owner.lastName }
  })

  verifications: Record<string, Json[]> = {
    'k-1': [{ verificationId: 'v-1', credentialId: 'k-1', source: 'NpiDataStateBoard', status: 'Verified', checkedTimestamp: '2026-10-02T06:10:00', notes: 'Matched on the NPPES record.' }],
  }

  alerts: Json[] = [
    { alertId: 'a-1', clinicianId: 'c-dana', clinicianFirstName: 'Dana', clinicianLastName: 'Reyes', credentialId: 'k-3', type: 'Expired', message: 'Florida RN license expired on 30 Sep 2026.', raisedTimestamp: '2026-10-01T03:00:00', acknowledgedTimestamp: null },
    { alertId: 'a-2', clinicianId: 'c-dana', clinicianFirstName: 'Dana', clinicianLastName: 'Reyes', credentialId: 'k-2', type: 'Expiring30Days', message: 'BLS certificate expires in 19 days.', raisedTimestamp: '2026-10-05T03:00:00', acknowledgedTimestamp: null },
    { alertId: 'a-3', clinicianId: 'c-ines', clinicianFirstName: 'Ines', clinicianLastName: 'Albrecht', credentialId: null, type: 'ExclusionHit', message: 'Listed on OIG LEIE.', raisedTimestamp: '2026-10-20T03:00:00', acknowledgedTimestamp: null },
  ]

  packets: (Json & { packetId: string; clinicianId: string; token: string })[] = []

  staff: { staffUserId: string; email: string; displayName: string; role: string; isActive: boolean; lastLoginTimestamp: string | null }[] = [
    { staffUserId: 's-1', email: 'admin@test.com', displayName: 'Priya Natarajan', role: 'Admin', isActive: true, lastLoginTimestamp: `${TODAY}T08:15:00` },
    { staffUserId: 's-2', email: 'viewer@test.com', displayName: 'Sam Okafor', role: 'Viewer', isActive: true, lastLoginTimestamp: null },
  ]
  /** Passwords chosen through a setup link. The seeded accounts use PASSWORD. */
  passwords: Record<string, string> = {}
  /** Outstanding setup links: token to the address it was issued to. */
  setupLinks: Record<string, string> = {}
  /** Every page view and file download of a packet, newest last. */
  accesses: { packetId: string; at: string; documentId: string | null; fileName: string | null }[] = []
  /** Evidence files attached to a credential. */
  evidence: Record<string, { credentialDocumentId: string; fileName: string; contentType: string; sizeBytes: number }[]> = {
    'k-1': [{ credentialDocumentId: 'd-1', fileName: 'tx-board-lookup.png', contentType: 'image/png', sizeBytes: 182_400 }],
  }
  seq = 1

  find(id: string) {
    return this.credentials.find((c) => c.credentialId === id)
  }
}

/** The staff-facing packet never carries its token; it is shown once, at creation. */
function withoutToken(packet: Json & { token: string }) {
  const copy: Json = { ...packet }
  delete copy.token
  return copy
}

function page<T>(items: T[], url: URL) {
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

const ok = (route: Route, body: unknown, status = 200) =>
  route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })
const fail = (route: Route, status: number, title: string) =>
  route.fulfill({ status, contentType: 'application/problem+json', body: JSON.stringify({ title, status }) })

export async function installApi(context: BrowserContext, world: World) {
  await context.route('**/api/v1/**', async (route) => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace(/^\/api\/v1\//, '')
    const segments = path.split('/')
    const method = request.method()
    const body = request.postData() && request.headers()['content-type']?.includes('json') ? JSON.parse(request.postData()!) : {}
    const bearer = request.headers()['authorization']?.replace('Bearer ', '') ?? ''
    const email = bearer.startsWith('tok-') ? bearer.slice(4) : null

    // ---- anonymous ----
    if (method === 'POST' && path === 'auth/login') {
      const seat = world.staff.find((s) => s.email === body.email)
      const expected = world.passwords[body.email] ?? (['admin@test.com', 'viewer@test.com', 'clinician1@test.com'].includes(body.email) ? PASSWORD : null)
      if ((!seat && body.email !== 'clinician1@test.com') || (seat && !seat.isActive) || expected === null || body.password !== expected) return fail(route, 401, 'Unauthorized')
      return ok(route, { accessToken: `tok-${body.email}`, expiresAtUtc: '2026-10-25T09:00:00', role: seat ? 'staff' : 'clinician', userId: seat ? seat.staffUserId : 'c-dana' })
    }
    if (method === 'POST' && path === 'auth/password/reset') {
      if (world.setupLinks[body.token] !== body.email) return fail(route, 401, 'Unauthorized')
      world.passwords[body.email] = body.newPassword
      delete world.setupLinks[body.token]
      return route.fulfill({ status: 204 })
    }
    if (method === 'GET' && segments[0] === 'packet' && segments.length === 2 && !['clinician'].includes(segments[1])) {
      const packet = world.packets.find((p) => p.token === decodeURIComponent(segments[1]))
      if (!packet || packet.revokedTimestamp) return fail(route, 401, 'Unauthorized')
      packet.viewCount = (packet.viewCount as number) + 1
      world.accesses.push({ packetId: packet.packetId, at: `${TODAY}T11:02:00`, documentId: null, fileName: null })
      const ids = packet.credentialIds as string[]
      const owner = clinicians.find((c) => c.clinicianId === packet.clinicianId)!
      return ok(route, {
        title: packet.title, recipientNote: packet.recipientNote, clinicianName: `${owner.firstName} ${owner.lastName}`, npi: owner.npi, profession: owner.profession,
        expiresTimestamp: packet.expiresTimestamp, asOfTimestamp: `${TODAY}T10:00:00`, includeEvidence: packet.includeEvidence,
        items: ids.map((id) => world.find(id)!).map((c) => ({ type: c.type, issuingBody: c.issuingBody, issuingState: c.issuingState, number: c.number, expiryDate: c.expiryDate, status: c.status, verifiedSource: 'NpiDataStateBoard', verifiedTimestamp: '2026-10-02T06:10:00', documents: packet.includeEvidence ? (world.evidence[c.credentialId as string] ?? []) : [] })),
      })
    }
    if (method === 'GET' && segments[0] === 'packet' && segments.length === 3 && segments[2] === 'pdf' && world.packets.some((p) => p.token === decodeURIComponent(segments[1]))) {
      const packet = world.packets.find((p) => p.token === decodeURIComponent(segments[1]))!
      if (packet.revokedTimestamp) return fail(route, 401, 'Unauthorized')
      world.accesses.push({ packetId: packet.packetId, at: `${TODAY}T11:03:00`, documentId: null, fileName: null })
      return route.fulfill({ status: 200, contentType: 'application/pdf', headers: { 'content-disposition': 'attachment; filename="packet.pdf"' }, body: '%PDF-1.4 packet' })
    }
    if (method === 'GET' && segments[0] === 'packet' && segments.length === 4 && segments[2] === 'document') {
      const packet = world.packets.find((p) => p.token === decodeURIComponent(segments[1]))
      const file = packet && packet.includeEvidence && !packet.revokedTimestamp
        ? (packet.credentialIds as string[]).flatMap((id) => world.evidence[id] ?? []).find((d) => d.credentialDocumentId === segments[3])
        : undefined
      if (!packet || !file) return fail(route, 401, 'Unauthorized')
      world.accesses.push({ packetId: packet.packetId, at: `${TODAY}T11:05:00`, documentId: file.credentialDocumentId, fileName: file.fileName })
      return route.fulfill({ status: 200, contentType: file.contentType, headers: { 'content-disposition': `attachment; filename="${file.fileName}"` }, body: 'evidence-bytes' })
    }

    // ---- everything else needs a session ----
    if (!email) return fail(route, 401, 'Unauthorized')
    const isClinician = email.startsWith('clinician')
    const person = world.staff.find((s) => s.email === email)
    const seat = person?.role ?? 'Admin'

    if (path === 'auth/me') {
      return ok(route, isClinician
        ? { userId: 'c-dana', clinicianId: 'c-dana', role: 'clinician', displayName: 'Dana Reyes', permissions: [] }
        
        : { userId: person?.staffUserId ?? 's-1', role: 'staff', displayName: person?.displayName ?? 'Staff', seatRole: seat, permissions: seat === 'Admin' ? PERMISSIONS.admin : PERMISSIONS.viewer })
    }
    const canWrite = !isClinician && seat === 'Admin'

    if (segments[0] === 'staff') {
      if (seat !== 'Admin') return fail(route, 403, 'Forbidden')
      const view = (s: (typeof world.staff)[number]) => ({ ...s, isCurrentUser: s.email === email })
      const link = (s: (typeof world.staff)[number]) => {
        const token = `setup${world.seq++}tokenabcdefghijklmnop`
        world.setupLinks[token] = s.email
        return { staffUser: view(s), token, expiresTimestamp: '2026-10-31T10:00:00' }
      }
      if (method === 'GET') return ok(route, { items: [...world.staff].sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.displayName.localeCompare(b.displayName)).map(view) })
      if (method === 'POST' && segments[2] === 'setup-link') {
        const s = world.staff.find((x) => x.staffUserId === segments[1])
        return s ? ok(route, link(s)) : fail(route, 404, 'Not found')
      }
      if (method === 'POST') {
        if (world.staff.some((s) => s.email === String(body.email).toLowerCase())) return fail(route, 409, 'A staff seat with that email already exists.')
        const s = { staffUserId: `seat-${world.seq++}`, email: String(body.email).toLowerCase(), displayName: body.displayName, role: body.role, isActive: true, lastLoginTimestamp: null }
        world.staff.push(s)
        return ok(route, link(s))
      }
      if (method === 'PUT') {
        const s = world.staff.find((x) => x.staffUserId === body.staffUserId)
        if (!s) return fail(route, 404, 'Not found')
        if (s.email === email && (body.role !== s.role || !body.isActive)) return fail(route, 400, 'You cannot change your own role or deactivate your own seat.')
        Object.assign(s, { displayName: body.displayName, role: body.role, isActive: body.isActive })
        return ok(route, view(s))
      }
    }

    if (path === 'compact-jurisdiction')
      return ok(route, { items: [['TX', 'Implemented'], ['FL', 'Implemented'], ['MA', 'NotYetImplemented']].map(([stateCode, implementationStatus]) => ({ stateCode, compact: 'NLC', isMember: true, implementationStatus, effectiveDate: null, verifiedOn: '2026-10-27' })) })
    if (path === 'brand') return ok(route, { items: [{ brandId: 'b-1', name: 'Northline Staffing', isActive: true }, { brandId: 'b-2', name: 'Harbor Allied', isActive: true }] })

    if (segments[0] === 'clinician') {
      if (segments[1] === 'me') return ok(route, clinicians[0])
      if (segments[1]) {
        const c = clinicians.find((x) => x.clinicianId === segments[1])
        return c ? ok(route, c) : fail(route, 404, 'Not found')
      }
      const search = (url.searchParams.get('Search') ?? '').toLowerCase()
      const brands = url.searchParams.getAll('BrandFilter')
      const rows = clinicians.filter((c) => (!search || `${c.firstName} ${c.lastName} ${c.email} ${c.npi ?? ''}`.toLowerCase().includes(search)) && (!brands.length || brands.includes(c.brandId)))
      return ok(route, page(rows, url))
    }

    if (segments[0] === 'credential' && segments.length === 1 && method === 'GET') {
      let rows = world.credentials
      const owner = url.searchParams.get('ClinicianFilter')
      if (owner) rows = rows.filter((c) => c.clinicianId === owner)
      const within = url.searchParams.get('ExpiringWithinDays')
      if (within) rows = rows.filter((c) => c.daysUntilExpiry !== null && c.daysUntilExpiry >= 0 && c.daysUntilExpiry <= Number(within))
      const types = url.searchParams.getAll('TypeFilter')
      if (types.length) rows = rows.filter((c) => types.includes(c.type))
      const statuses = url.searchParams.getAll('StatusFilter')
      if (statuses.length) rows = rows.filter((c) => statuses.includes(c.status))
      return ok(route, page(rows, url))
    }

    if (path === 'verification/queue') {
      const rows = world.credentials.filter((c) => c.status === 'Unverified' || c.status === 'Flagged').map((c) => ({
        credentialId: c.credentialId, clinicianId: c.clinicianId, clinicianFirstName: c.clinicianFirstName, clinicianLastName: c.clinicianLastName,
        npi: clinicians.find((x) => x.clinicianId === c.clinicianId)?.npi, type: c.type, issuingState: c.issuingState, number: c.number, expiryDate: c.expiryDate,
        daysUntilExpiry: c.daysUntilExpiry, status: c.status, addedTimestamp: '2026-10-03T09:00:00', canTryAutomatic: c.type === 'StateLicense',
      }))
      return ok(route, page(rows, url))
    }
    if (segments[0] === 'verification' && segments[1] === 'credential' && segments[3] === 'history') {
      return ok(route, { items: world.verifications[segments[2]] ?? [] })
    }
    if (method === 'POST' && path === 'verification') {
      if (!canWrite) return fail(route, 403, 'Forbidden')
      const row = { verificationId: `v-${world.seq++}`, credentialId: body.credentialId, source: 'Manual', status: body.status, checkedTimestamp: `${TODAY}T10:30:00`, notes: body.notes ?? null, evidenceDocumentId: body.evidenceDocumentId ?? null }
      ;(world.verifications[body.credentialId] ??= []).unshift(row)
      const c = world.find(body.credentialId)
      if (c) c.status = body.status === 'Verified' ? 'Verified' : body.status === 'Failed' ? 'Rejected' : 'Flagged'
      return ok(route, row)
    }

    if (segments[0] === 'credential-document') return ok(route, { items: [{ credentialDocumentId: 'd-1', clinicianId: segments[2], fileName: 'tx-board-lookup.png', contentType: 'image/png', sizeBytes: 182_400, uploadedTimestamp: '2026-10-02T06:12:00' }] })
    if (segments[0] === 'exclusion-check') return ok(route, { items: [{ exclusionCheckId: 'x-1', clinicianId: segments[2], listName: 'OIG LEIE', source: 'NpiDataExclusion', outcome: segments[2] === 'c-ines' ? 'Listed' : 'Clear', checkedTimestamp: '2026-10-20T03:00:00', detail: null }] })
    if (segments[0] === 'reference') return ok(route, { items: [{ referenceRequestId: 'r-1', clinicianId: segments[2], refereeName: 'Dr. Helen Park', refereeEmail: 'helen.park@example.org', status: 'Received', requestedTimestamp: '2026-10-08T09:00:00', expiresTimestamp: '2026-10-22T09:00:00', response: { relationship: 'Charge physician', howLong: '3 years', rating: 5, wouldRecommend: true, comments: 'Calm under pressure and thorough with handoffs.' } }] })

    if (segments[0] === 'alert') {
      if (method === 'PUT') {
        const a = world.alerts.find((x) => x.alertId === segments[1])
        if (a) a.acknowledgedTimestamp = `${TODAY}T10:45:00`
        return ok(route, a)
      }
      let rows = world.alerts
      if (url.searchParams.get('IncludeAcknowledged') !== 'true') rows = rows.filter((a) => !a.acknowledgedTimestamp)
      const types = url.searchParams.getAll('TypeFilter')
      if (types.length) rows = rows.filter((a) => types.includes(a.type as string))
      return ok(route, page(rows, url))
    }

    if (segments[0] === 'packet') {
      if (segments[1] === 'clinician') {
        return ok(route, { items: world.packets.filter((p) => p.clinicianId === segments[2]).map(withoutToken) })
      }
      if (segments[2] === 'pdf' && method === 'GET') {
        return route.fulfill({ status: 200, contentType: 'application/pdf', body: '%PDF-1.4 staff packet' })
      }
      if (segments[2] === 'access') {
        return ok(route, { items: world.accesses.filter((a) => a.packetId === segments[1]).reverse().map((a, i) => ({ packetAccessId: `pa-${i}`, accessedTimestamp: a.at, ipAddress: '203.0.113.7', credentialDocumentId: a.documentId, fileName: a.fileName })) })
      }
      if (method === 'POST') {
        if (!canWrite) return fail(route, 403, 'Forbidden')
        const id = `p-${world.seq++}`
        const token = `tok${world.seq}abcdefghijklmnop`
        const packet = { packetId: id, clinicianId: body.clinicianId, title: body.title, recipientNote: body.recipientNote ?? null, createdTimestamp: `${TODAY}T10:50:00`, expiresTimestamp: '2026-11-07T10:50:00', revokedTimestamp: null as string | null, isClosed: false, itemCount: body.credentialIds.length, viewCount: 0, lastViewedTimestamp: null, credentialIds: body.credentialIds, includeEvidence: body.includeEvidence === true, token }
        world.packets.push(packet)
        return ok(route, { packet: withoutToken(packet), token }, 201)
      }
      if (method === 'PUT' && segments[2] === 'revoke') {
        const p = world.packets.find((x) => x.packetId === segments[1])
        if (p) { p.revokedTimestamp = `${TODAY}T11:10:00`; p.isClosed = true }
        return ok(route, p)
      }
    }
    return fail(route, 404, `No mock for ${method} ${path}`)
  })
}

export function signInUrl() {
  return '/login'
}
