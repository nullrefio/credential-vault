import { ErrorNotice, PageHead } from '../../components/ui'
import { PartnerKeysSection } from '../../components/vault/PartnerKeysSection'
import { SkeletonList } from '../../components/Skeleton'
import { StatusBadge } from '../../components/StatusBadge'
import { useMe } from '../../auth/auth'
import { can } from '../../lib/permissions'
import { formatDateTime } from '../../lib/format'
import { useIntegrationStatus, usePushHirehub } from '../../lib/queries'
import type { IntegrationCard } from '../../lib/types'

const NAMES: Record<string, { title: string; about: string }> = {
  HireHub: { title: 'HireHub', about: 'Sends each clinician’s credential standing (one word and counts, nothing identifying) to the hiring system.' },
  JobBoard: { title: 'Job board', about: 'Lets a job board show a “Verified by Credential Vault” badge on a profile and read a standing by NPI.' },
  Vms: { title: 'Vendor management systems', about: 'Sends a cleared clinician’s packet to a facility’s vendor management system and follows its answer.' },
}

function Card({ card, children }: { card: IntegrationCard; children?: React.ReactNode }) {
  const name = NAMES[card.service] ?? { title: card.service, about: '' }
  const errors = card.recentErrors ?? []
  return (
    <section className="card integration-card" aria-labelledby={`int-${card.service}`}>
      <div className="integration-head">
        <h2 id={`int-${card.service}`}>{name.title}</h2>
        <StatusBadge display={card.connected ? { label: 'Connected', tone: 'good', glyph: '✓' } : { label: 'Not connected', tone: 'neutral', glyph: '–' }} />
      </div>
      <p className="muted small">{name.about}</p>
      <dl className="facts-list">
        <div>
          <dt>Last activity</dt>
          <dd>{card.lastActivityTimestamp ? formatDateTime(card.lastActivityTimestamp) : 'None yet'}</dd>
        </div>
        <div>
          <dt>Items in the last 7 days</dt>
          <dd>{card.itemsLast7Days}</dd>
        </div>
        <div>
          <dt>Failures in the last 7 days</dt>
          <dd>{card.failuresLast7Days}</dd>
        </div>
      </dl>
      {errors.length > 0 && (
        <>
          <h3>Recent errors</h3>
          <ul className="plain-list">
            {errors.map((e, i) => (
              <li key={i}>
                <span className="muted small">{formatDateTime(e.occurredTimestamp)}</span> {e.message}
              </li>
            ))}
          </ul>
        </>
      )}
      {children}
    </section>
  )
}

/** Where the outside connections stand: HireHub, the job board and the facilities' vendor management systems. */
export default function IntegrationsPage() {
  const me = useMe()
  const status = useIntegrationStatus()
  const push = usePushHirehub()
  const manage = can(me, 'IntegrationManage')
  const cards = status.data?.cards ?? []
  const byName = (service: string) => cards.find((c) => c.service === service)
  const hirehub = byName('HireHub')

  return (
    <>
      <PageHead title="Integrations" subtitle="The systems this site sends to and answers, and how each is doing." />
      {status.isPending ? (
        <SkeletonList rows={3} badge label="Loading integrations" />
      ) : status.isError ? (
        <ErrorNotice error={status.error} onRetry={() => status.refetch()} />
      ) : (
        <div className="integration-grid">
          {hirehub && (
            <Card card={hirehub}>
              {manage && (
                <div className="integration-actions">
                  <button type="button" className="btn" disabled={push.isPending} onClick={() => push.mutate()}>
                    {push.isPending ? 'Pushing…' : 'Push now'}
                  </button>
                  {push.isError && <ErrorNotice error={push.error} />}
                  {push.isSuccess && (
                    <p role="status" className="muted small">
                      Pushed {push.data.pushed} clinician{push.data.pushed === 1 ? '' : 's'}
                      {push.data.failed > 0 ? `, ${push.data.failed} failed` : ''}
                      {push.data.skipped > 0 ? `, ${push.data.skipped} not sent` : ''}.
                    </p>
                  )}
                </div>
              )}
            </Card>
          )}
          {byName('JobBoard') && <Card card={byName('JobBoard')!} />}
          {byName('Vms') && <Card card={byName('Vms')!} />}
        </div>
      )}
      <PartnerKeysSection canManage={manage} />
    </>
  )
}
