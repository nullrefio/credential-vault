import { Fragment, useState } from 'react'
import { Link } from 'react-router-dom'
import { ConfirmDialog, Empty, ErrorNotice } from '../ui'
import { SkeletonRegion, Skeleton, SkeletonTable } from '../Skeleton'
import { StatusBadge } from '../StatusBadge'
import { downloadPacketPdf } from '../../lib/api'
import { formatDateTime } from '../../lib/format'
import { usePacketAccess, usePackets, useRevokePacket } from '../../lib/queries'
import type { Packet } from '../../lib/types'

function packetState(p: Packet): { label: string; tone: 'good' | 'neutral' | 'bad' } {
  if (p.revokedTimestamp) return { label: 'Revoked', tone: 'bad' }
  if (p.isClosed) return { label: 'Expired', tone: 'neutral' }
  return { label: 'Open', tone: 'good' }
}

export function PacketsSection({ clinicianId, canRevoke, canCreate }: { clinicianId: string; canRevoke: boolean; canCreate: boolean }) {
  const packets = usePackets(clinicianId)
  const revoke = useRevokePacket(clinicianId)
  const [revoking, setRevoking] = useState<Packet | null>(null)
  const [openLog, setOpenLog] = useState<string | null>(null)
  const [pdfFailed, setPdfFailed] = useState(false)

  return (
    <section aria-labelledby="packets-heading">
      {pdfFailed && <p role="alert" className="notice error">The PDF could not be downloaded. Try again.</p>}
      <div className="row between">
        <h2 id="packets-heading">Packets</h2>
        {canCreate && (
          <Link className="btn primary" to={`/staff/packets?clinician=${clinicianId}`}>
            Build a packet
          </Link>
        )}
      </div>
      <p className="muted small">A packet is a link a hospital can open without signing in. It shows live status, and every view is logged.</p>

      {packets.isPending ? (
        <SkeletonTable
          rows={3}
          label="Loading packets"
          columns={[
            { header: 'Packet', cell: 'two-line' },
            { header: 'State', cell: 'badge' },
            { header: 'Credentials', cell: 'short' },
            { header: 'Open until', cell: 'mono' },
            { header: 'Views', cell: 'two-line' },
            { header: '', cell: 'actions-2' },
          ]}
        />
      ) : packets.isError ? (
        <ErrorNotice error={packets.error} onRetry={() => packets.refetch()} />
      ) : packets.data.items.length === 0 ? (
        <Empty>No packets have been shared.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">Packet</th>
                <th scope="col">State</th>
                <th scope="col">Credentials</th>
                <th scope="col">Open until</th>
                <th scope="col">Views</th>
                <th scope="col">
                  <span className="visually-hidden">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {packets.data.items.map((p) => {
                const state = packetState(p)
                return (
                  <Fragment key={p.packetId}>
                  <tr>
                    <td>
                      {p.title}
                      {p.recipientNote && <div className="muted small">For {p.recipientNote}</div>}
                      {p.includeEvidence && <div className="muted small">Evidence files shared</div>}
                    </td>
                    <td>
                      <StatusBadge display={{ label: state.label, tone: state.tone, glyph: state.tone === 'good' ? '\u2713' : '\u2715' }} />
                    </td>
                    <td>{p.itemCount}</td>
                    <td className="nowrap">{formatDateTime(p.expiresTimestamp)}</td>
                    <td>
                      {p.viewCount}
                      {p.lastViewedTimestamp && <div className="muted small">Last {formatDateTime(p.lastViewedTimestamp)}</div>}
                    </td>
                    <td className="actions">
                      <div className="row" style={{ justifyContent: 'flex-end' }}>
                        <button type="button" className="btn small" aria-expanded={openLog === p.packetId} onClick={() => setOpenLog(openLog === p.packetId ? null : p.packetId)}>
                          Access log
                        </button>
                        <button type="button" className="btn small" onClick={() => { setPdfFailed(false); void downloadPacketPdf(p.packetId, p.title).catch(() => setPdfFailed(true)) }}>
                          Download PDF
                        </button>
                        {canRevoke && !p.isClosed && (
                          <button type="button" className="btn small danger" onClick={() => setRevoking(p)}>
                            Revoke
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                  {openLog === p.packetId && (
                    <tr>
                      <td colSpan={6}>
                        <AccessLog packetId={p.packetId} />
                      </td>
                    </tr>
                  )}
                  </Fragment>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      {revoking && (
        <ConfirmDialog
          title="Revoke this packet?"
          consequence="The link stops working immediately for everyone who has it. You can build a new packet, but this link cannot be reopened."
          confirmLabel="Revoke link"
          busy={revoke.isPending}
          error={revoke.error}
          onClose={() => { revoke.reset(); setRevoking(null) }}
          onConfirm={() => revoke.mutate(revoking.packetId, { onSuccess: () => setRevoking(null) })}
        />
      )}
    </section>
  )
}

function AccessLog({ packetId }: { packetId: string }) {
  const log = usePacketAccess(packetId, true)
  if (log.isPending) {
    return (
      <SkeletonRegion label="Loading the access log">
        {[0, 1].map((i) => (
          <div className="sk-cell small" key={i}>
            <Skeleton small w={i ? '58%' : '72%'} />
          </div>
        ))}
      </SkeletonRegion>
    )
  }
  if (log.isError) return <ErrorNotice error={log.error} />
  if (log.data.items.length === 0) return <p className="muted small">Not opened yet.</p>
  return (
    <ul className="small" style={{ textAlign: 'left', margin: 0, paddingLeft: '1.1rem' }}>
      {log.data.items.map((a) => (
        <li key={a.packetAccessId}>
          {formatDateTime(a.accessedTimestamp)} &middot; {a.credentialDocumentId ? `Downloaded ${a.fileName ?? 'a file'}` : 'Viewed'} &middot; {a.ipAddress ?? 'unknown address'}
        </li>
      ))}
    </ul>
  )
}
