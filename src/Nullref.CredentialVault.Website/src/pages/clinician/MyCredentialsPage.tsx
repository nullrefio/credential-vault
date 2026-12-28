import { CredentialsSection } from '../../components/vault/CredentialsSection'
import { HealthSection } from '../../components/vault/HealthSection'
import { MyAgreementsSection } from '../../components/vault/MyAgreementsSection'
import { DocumentsSection } from '../../components/vault/DocumentsSection'
import { ErrorNotice, PageHead } from '../../components/ui'
import { SkeletonList } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { expiryPhrase, typeLabel } from '../../lib/format'
import { useAssignments, useCredentials } from '../../lib/queries'
import { AssignmentChecklist, ReadinessBadge, dateSpan } from '../../components/vault/AssignmentParts'

/**
 * A clinician's own page. The alert endpoints are staff-only, so "needs attention" is derived here from the
 * clinician's own credentials: anything not yet verified, or expiring within 90 days.
 */
export default function MyCredentialsPage() {
  const me = useMe()
  const clinicianId = me.clinicianId ?? ''
  const credentials = useCredentials({ clinicianFilter: clinicianId, pageSize: 100, order: 'expiryDate,asc' })

  const next = useAssignments({ clinicianId, includeChecklist: true, statusFilter: ['Pending', 'Submitted', 'Confirmed', 'Active'], order: 'startDate,asc', pageSize: 1 })
  const upcoming = next.data?.items[0]

  const attention = (credentials.data?.items ?? []).filter((c) => {
    if (c.status === 'Expired' || c.status === 'Expiring' || c.status === 'Flagged' || c.status === 'Rejected') return true
    return false
  })
  const missing = (credentials.data?.items ?? []).filter((c) => c.status === 'Unverified')

  return (
    <>
      <PageHead title="My credentials" subtitle="Keep these up to date. Your recruiter checks each one against its source." />

      {upcoming && (
        <section aria-labelledby="next-heading">
          <h2 id="next-heading">Your next assignment</h2>
          <p>
            <strong>{upcoming.facilityName}</strong>
            {upcoming.unit ? `, ${upcoming.unit}` : ''} &middot; {dateSpan(upcoming)} <ReadinessBadge status={upcoming.readinessStatus} />
          </p>
          <p className="muted small">
            {upcoming.gapCount === 0
              ? 'Everything the facility asks for is on file.'
              : 'Upload what is missing below, or renew what is about to lapse, so you are cleared before you start.'}
          </p>
          <AssignmentChecklist items={upcoming.checklist ?? []} caption={`What ${upcoming.facilityName} needs from you`} />
        </section>
      )}

      <section aria-labelledby="attention-heading">
        <h2 id="attention-heading">Needs your attention</h2>
        {credentials.isPending ? (
          <SkeletonList rows={2} label="Loading your credentials" />
        ) : credentials.isError ? (
          <ErrorNotice error={credentials.error} onRetry={() => credentials.refetch()} />
        ) : attention.length === 0 && missing.length === 0 ? (
          <p className="muted">Nothing right now.</p>
        ) : (
          <ul className="plain-list">
            {attention.map((c) => (
              <li key={c.credentialId}>
                <strong>{typeLabel(c.type)}</strong>
                {c.issuingState ? ` (${c.issuingState})` : ''}:{' '}
                {c.status === 'Expired'
                  ? 'expired. Upload the renewed document.'
                  : c.status === 'Expiring'
                    ? `${expiryPhrase(c.daysUntilExpiry)}. Renew it soon.`
                    : 'your recruiter found a problem and will be in touch.'}
              </li>
            ))}
            {missing.map((c) => (
              <li key={c.credentialId}>
                <strong>{typeLabel(c.type)}</strong>
                {c.issuingState ? ` (${c.issuingState})` : ''}: not verified yet. Upload a copy so it can be checked.
              </li>
            ))}
          </ul>
        )}
      </section>

      <CredentialsSection
        clinicianId={clinicianId}
        clinicianName={me.displayName}
        hasNpi={false}
        canAdd
        canEdit
        canDelete={false}
        canVerify={false}
      />
      <HealthSection clinicianId={clinicianId} clinicianName={me.displayName} self canAdd canEdit />
      <MyAgreementsSection clinicianId={clinicianId} clinicianName={me.displayName} />
      <DocumentsSection clinicianId={clinicianId} canUpload canDelete={false} />
    </>
  )
}
