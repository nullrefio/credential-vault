import { useParams } from 'react-router-dom'
import { Seal } from '../components/Seal'
import { CredentialStatusBadge } from '../components/StatusBadge'
import { ErrorNotice } from '../components/ui'
import { PacketPageSkeleton } from '../components/PageSkeletons'
import { ApiError, packetDocumentUrl, packetPdfUrl } from '../lib/api'
import { formatDate, formatDateTime, formatFileSize, typeLabel } from '../lib/format'
import { usePublicPacket } from '../lib/queries'
import { sourceLabel } from '../lib/status'

/**
 * What the recipient of a packet link sees. No sign-in. Status is live as of the moment of viewing, not a snapshot, and the
 * API logs every successful view. A wrong, expired or revoked link gets one flat message that says which of those it was
 * to nobody.
 */
export default function PublicPacketPage() {
  const { token = '' } = useParams()
  const packet = usePublicPacket(token)

  if (packet.isPending) return <PacketPageSkeleton />

  if (packet.isError) {
    const refused = packet.error instanceof ApiError && packet.error.status === 401
    return refused ? (
      <div className="centered card">
        <h1>This link cannot be opened</h1>
        <p className="muted">
          The link is not valid, has expired, or was withdrawn by the sender. Ask the sender for a new one.
        </p>
      </div>
    ) : (
      <ErrorNotice error={packet.error} onRetry={() => packet.refetch()} />
    )
  }

  const data = packet.data
  const items = data.items ?? []
  const total = items.length
  const bad = items.filter((i) => i.status === 'Expired' || i.status === 'Flagged' || i.status === 'Rejected').length
  const soon = items.filter((i) => i.status === 'Expiring').length
  const unchecked = items.filter((i) => i.status === 'Unverified').length
  const standing =
    total === 0
      ? null
      : bad > 0
        ? { tone: 'bad', glyph: '\u2715', text: `${bad} of ${total} ${bad === 1 ? 'needs' : 'need'} attention` }
        : unchecked > 0
          ? { tone: 'warn', glyph: '!', text: `${unchecked} of ${total} not yet verified` }
          : soon > 0
            ? { tone: 'warn', glyph: '!', text: `All ${total} verified, ${soon} expiring soon` }
            : { tone: 'good', glyph: '\u2713', text: total === 1 ? 'The credential is verified and current' : `All ${total} credentials verified and current` }

  return (
    <div className="stack packet-wrap">
      <div className="card">
        <div className="letterhead">
          <Seal size={64} />
          <div>
            <h1>{data.title}</h1>
            <div className="muted">Credential packet for {data.clinicianName}</div>
            {standing && (
              <div className={`standing tone-${standing.tone}`}>
                <span aria-hidden="true">{standing.glyph}</span>
                {standing.text}
              </div>
            )}
          </div>
        </div>
        <dl className="kv">
          {data.profession && (
            <>
              <dt>Profession</dt>
              <dd>{data.profession}</dd>
            </>
          )}
          {data.npi && (
            <>
              <dt>NPI</dt>
              <dd className="mono">{data.npi}</dd>
            </>
          )}
          {data.recipientNote && (
            <>
              <dt>Prepared for</dt>
              <dd>{data.recipientNote}</dd>
            </>
          )}
          <dt>Status as of</dt>
          <dd>{formatDateTime(data.asOfTimestamp)}</dd>
          <dt>Link open until</dt>
          <dd>{formatDateTime(data.expiresTimestamp)}</dd>
        </dl>
        <p style={{ marginTop: '0.75rem' }}>
          <a className="btn" href={packetPdfUrl(token)} download>
            Download PDF
          </a>{' '}
          <span className="muted small">One page of detail for each credential, with where and when it was checked.</span>
        </p>
      </div>

      <section aria-labelledby="packet-credentials">
        <h2 id="packet-credentials" style={{ marginBottom: '0.6rem' }}>Credentials</h2>
        {items.length === 0 ? (
          <p className="muted">This packet has no credentials.</p>
        ) : (
          <div className="table-wrap">
            <table className="data">
              <caption className="visually-hidden">Credentials in this packet and their current status</caption>
              <thead>
                <tr>
                  <th scope="col">Credential</th>
                  <th scope="col">Issued by</th>
                  <th scope="col">Number</th>
                  <th scope="col">Expires</th>
                  <th scope="col">Status</th>
                  <th scope="col">Last verified</th>
                  {data.includeEvidence && <th scope="col">Evidence files</th>}
                </tr>
              </thead>
              <tbody>
                {items.map((item, index) => (
                  <tr key={`${item.type}-${item.number ?? index}`}>
                    <td>
                      {typeLabel(item.type)}
                      {item.issuingState ? ` (${item.issuingState})` : ''}
                    </td>
                    <td>{item.issuingBody ?? '\u2014'}</td>
                    <td className="mono">{item.number ?? '\u2014'}</td>
                    <td className="nowrap">{formatDate(item.expiryDate)}</td>
                    <td>
                      <CredentialStatusBadge status={item.status} />
                    </td>
                    <td>
                      {formatDate(item.verifiedTimestamp)}
                      <div className="muted small">{sourceLabel(item.verifiedSource)}</div>
                    </td>
                    {data.includeEvidence && (
                      <td>
                        {(item.documents ?? []).length === 0 ? (
                          <span className="muted">None attached</span>
                        ) : (
                          <ul className="plain-list">
                            {(item.documents ?? []).map((d) => (
                              <li key={d.credentialDocumentId}>
                                <a href={packetDocumentUrl(token, d.credentialDocumentId)} download={d.fileName}>
                                  {d.fileName}
                                </a>{' '}
                                <span className="muted small">{formatFileSize(d.sizeBytes)}</span>
                              </li>
                            ))}
                          </ul>
                        )}
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <p className="muted small">
        {data.includeEvidence ? 'Each file you download is logged. ' : ''}Statuses are checked when you open this page. Confirm anything you rely on with the issuing
        board or organisation.
      </p>
    </div>
  )
}
