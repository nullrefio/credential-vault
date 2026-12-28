import { useRef, useState, type KeyboardEvent } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { AuditFileDialog } from '../../components/vault/AuditFileDialog'
import { AssignmentsSection } from '../../components/vault/AssignmentsSection'
import { CredentialsSection } from '../../components/vault/CredentialsSection'
import { DocumentsSection } from '../../components/vault/DocumentsSection'
import { ChecklistsSection } from '../../components/vault/ChecklistsSection'
import { HealthSection } from '../../components/vault/HealthSection'
import { ExclusionSection } from '../../components/vault/ExclusionSection'
import { MessagesSection } from '../../components/vault/MessagesSection'
import { PacketsSection } from '../../components/vault/PacketsSection'
import { ReferencesSection } from '../../components/vault/ReferencesSection'
import { ErrorNotice } from '../../components/ui'
import { ClinicianPageSkeleton } from '../../components/PageSkeletons'
import { useMe } from '../../auth/auth'
import { fullName, isNurseProfession } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useClinician, useClinicianIntegration } from '../../lib/queries'
import type { Permission } from '../../lib/types'

function initials(first: string | null | undefined, last: string | null | undefined): string {
  return `${(first ?? '').charAt(0)}${(last ?? '').charAt(0)}`.toUpperCase() || '?'
}

type TabKey = 'credentials' | 'health' | 'exclusions' | 'documents' | 'references' | 'assignments' | 'checklists' | 'packets' | 'messages'

const TABS: { key: TabKey; label: string; needs: Permission }[] = [
  { key: 'credentials', label: 'Credentials', needs: 'CredentialView' },
  { key: 'health', label: 'Health & screening', needs: 'CredentialView' },
  { key: 'exclusions', label: 'Exclusion checks', needs: 'ExclusionView' },
  { key: 'documents', label: 'Documents', needs: 'DocumentView' },
  { key: 'references', label: 'References', needs: 'ReferenceView' },
  { key: 'assignments', label: 'Assignments', needs: 'AssignmentView' },
  { key: 'checklists', label: 'Checklists', needs: 'ChecklistView' },
  { key: 'packets', label: 'Packets', needs: 'PacketView' },
  { key: 'messages', label: 'Messages', needs: 'MessageView' },
]

export default function ClinicianDetailPage() {
  const { clinicianId = '' } = useParams()
  const me = useMe()
  const clinician = useClinician(clinicianId)
  const hirehub = useClinicianIntegration(clinicianId, can(me, 'IntegrationView')).data
  const [auditing, setAuditing] = useState(false)
  const tabs = TABS.filter((t) => can(me, t.needs))
  // The selected tab lives in the address, so a link, a reload and the back button all land on the same tab.
  const [params, setParams] = useSearchParams()
  const active = tabs.find((t) => t.key === params.get('tab')) ?? tabs[0]
  const tabRefs = useRef<Record<string, HTMLButtonElement | null>>({})

  function select(key: TabKey) {
    const next = new URLSearchParams(params)
    next.set('tab', key)
    setParams(next, { replace: true })
  }

  function onTabKey(event: KeyboardEvent, index: number) {
    const move = { ArrowRight: 1, ArrowLeft: -1 }[event.key]
    const target =
      event.key === 'Home' ? 0 : event.key === 'End' ? tabs.length - 1 : move !== undefined ? (index + move + tabs.length) % tabs.length : null
    if (target === null) return
    event.preventDefault()
    select(tabs[target].key)
    tabRefs.current[tabs[target].key]?.focus()
  }

  if (clinician.isPending) return <ClinicianPageSkeleton tabs={tabs.map((t) => t.label)} />
  if (clinician.isError) return <ErrorNotice error={clinician.error} onRetry={() => clinician.refetch()} />
  const c = clinician.data
  const name = fullName(c.firstName, c.lastName) || c.email
  const hasNpi = !!c.npi

  return (
    <>
      <p className="small">
        <Link to="/staff/clinicians">&larr; Clinicians</Link>
      </p>
      <div className="person">
        <div className="avatar" aria-hidden="true">
          {initials(c.firstName, c.lastName)}
        </div>
        <div>
          <h1>{name}</h1>
          <div className="facts">
            <span>{c.profession ?? 'Clinician'}</span>
            <span>
              NPI <b className="mono">{c.npi ?? 'not on file'}</b>
            </span>
            <span>{c.brand}</span>
            <span>{c.email}</span>
            {hirehub?.inHirehub && (
              <span>
                In HireHub as candidate &middot; Standing: <b>{hirehub.standing}</b>
              </span>
            )}
          </div>
        </div>
        {can(me, 'ReportExport') && (
          <button type="button" className="btn" onClick={() => setAuditing(true)}>
            Audit file
          </button>
        )}
      </div>
      {auditing && <AuditFileDialog clinicianId={clinicianId} clinicianName={name} onClose={() => setAuditing(false)} />}

      <div role="tablist" aria-label="Clinician sections" className="tabs">
        {tabs.map((t, index) => (
          <button
            key={t.key}
            ref={(el) => {
              tabRefs.current[t.key] = el
            }}
            tabIndex={active?.key === t.key ? 0 : -1}
            onKeyDown={(e) => onTabKey(e, index)}
            type="button"
            role="tab"
            id={`tab-${t.key}`}
            aria-selected={active?.key === t.key}
            aria-controls="tab-panel"
            className={active?.key === t.key ? 'tab active' : 'tab'}
            onClick={() => select(t.key)}
          >
            {t.label}
          </button>
        ))}
      </div>

      <div role="tabpanel" id="tab-panel" aria-labelledby={active ? `tab-${active.key}` : undefined}>
        {active?.key === 'credentials' && (
          <CredentialsSection
            clinicianId={c.clinicianId}
            clinicianName={name}
            hasNpi={hasNpi}
            isNurse={isNurseProfession(c.profession)}
            canAdd={can(me, 'CredentialEdit')}
            canEdit={can(me, 'CredentialEdit')}
            canDelete={can(me, 'CredentialDelete')}
            canVerify={can(me, 'VerificationPerform')}
            showNeededFor={can(me, 'AssignmentView')}
          />
        )}
        {active?.key === 'health' && (
          <HealthSection
            clinicianId={c.clinicianId}
            clinicianName={name}
            canOrder={can(me, 'ScreeningOrder')}
            canAdd={can(me, 'CredentialEdit')}
            canEdit={can(me, 'CredentialEdit')}
          />
        )}
        {active?.key === 'checklists' && (
          <ChecklistsSection clinicianId={c.clinicianId} clinicianName={name} canAssign={can(me, 'ChecklistAssign')} canReview={can(me, 'ChecklistReview')} />
        )}
        {active?.key === 'assignments' && <AssignmentsSection clinicianId={c.clinicianId} canAdd={can(me, 'AssignmentEdit')} />}
        {active?.key === 'exclusions' && (
          <ExclusionSection clinicianId={c.clinicianId} hasNpi={hasNpi} canRun={can(me, 'ExclusionRun')} canRecord={can(me, 'VerificationPerform')} />
        )}
        {active?.key === 'documents' && (
          <DocumentsSection clinicianId={c.clinicianId} canUpload={can(me, 'DocumentUpload')} canDelete={can(me, 'DocumentDelete')} />
        )}
        {active?.key === 'references' && (
          <ReferencesSection clinicianId={c.clinicianId} canRequest={can(me, 'ReferenceRequest')} canVerify={can(me, 'ReferenceVerify')} canSeeMessages={can(me, 'MessageView')} />
        )}
        {active?.key === 'messages' && <MessagesSection clinicianId={c.clinicianId} canSend={can(me, 'MessageSend')} />}
        {active?.key === 'packets' && (
          <PacketsSection clinicianId={c.clinicianId} canRevoke={can(me, 'PacketRevoke')} canCreate={can(me, 'PacketCreate')} />
        )}
      </div>
    </>
  )
}
