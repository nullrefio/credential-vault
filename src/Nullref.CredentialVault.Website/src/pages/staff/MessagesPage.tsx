import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Empty, ErrorNotice, PageHead, Pager } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { ChannelGlyph, MessageDialog, MessageStatusBadge, messageHeadline } from '../../components/vault/MessageParts'
import { formatDateTime } from '../../lib/format'
import { useMessageCounts, useMessages } from '../../lib/queries'
import { MESSAGE_CHANNEL, MESSAGE_KIND, MESSAGE_STATUS } from '../../lib/status'
import type { Message, MessageChannel, MessageStatus } from '../../lib/types'

const PAGE_SIZE = 25
const STATUSES = ['Queued', 'Sent', 'Delivered', 'Failed', 'Bounced', 'OptedOut'] as const satisfies readonly MessageStatus[]

/** The outbox for everyone: every email and text, with counts by status. Status, channel and page live in the address. */
export default function MessagesPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? '1') || 1
  const status = STATUSES.find((s) => s === params.get('status'))
  const channel = (['Email', 'Sms'] as const).find((c) => c === params.get('channel')) as MessageChannel | undefined
  const set = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    if (key !== 'page') next.delete('page')
    setParams(next, { replace: true })
  }

  const counts = useMessageCounts()
  const messages = useMessages({ pageNumber: page, pageSize: PAGE_SIZE, order: 'queuedTimestamp,desc', statusFilter: status ? [status] : undefined, channel })
  const [open, setOpen] = useState<Message | null>(null)

  return (
    <>
      <PageHead title="Messages" subtitle="Every email and text sent to clinicians and staff. It refreshes by itself." />

      <div className="status-counts strip" role="group" aria-label="Filter by status">
        {STATUSES.map((s) => (
          <button key={s} type="button" aria-pressed={status === s} onClick={() => set('status', status === s ? '' : s)}>
            <span className="count">{counts.data?.byStatus?.[s] ?? '—'}</span>
            {MESSAGE_STATUS[s].label}
          </button>
        ))}
      </div>
      <div className="row filters">
        <label>
          <span className="visually-hidden">Channel</span>
          <select value={channel ?? ''} onChange={(e) => set('channel', e.target.value)}>
            <option value="">Email and text</option>
            <option value="Email">{MESSAGE_CHANNEL.Email}</option>
            <option value="Sms">{MESSAGE_CHANNEL.Sms}</option>
          </select>
        </label>
      </div>

      {messages.isPending || messages.isPlaceholderData ? (
        <SkeletonTable
          rows={8}
          label="Loading messages"
          columns={[{ header: '', cell: 'badge' }, { header: 'Message', cell: 'two-line' }, { header: 'To' }, { header: 'Status', cell: 'badge' }, { header: 'Queued', cell: 'date' }]}
        />
      ) : messages.isError ? (
        <ErrorNotice error={messages.error} onRetry={() => messages.refetch()} />
      ) : messages.data.items.length === 0 ? (
        <Empty>No messages match.</Empty>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th scope="col">
                    <span className="visually-hidden">Channel</span>
                  </th>
                  <th scope="col">Message</th>
                  <th scope="col">To</th>
                  <th scope="col">Status</th>
                  <th scope="col">Queued</th>
                </tr>
              </thead>
              <tbody>
                {messages.data.items.map((m) => (
                  <tr key={m.messageId}>
                    <td>
                      <ChannelGlyph channel={m.channel} />
                    </td>
                    <td>
                      <button type="button" className="linklike" onClick={() => setOpen(m)}>
                        {messageHeadline(m)}
                      </button>
                      <div className="muted small">{MESSAGE_KIND[m.kind]}</div>
                    </td>
                    <td>
                      {m.clinicianId ? <Link to={`/staff/clinicians/${m.clinicianId}?tab=messages`}>{m.clinicianName}</Link> : m.toAddress}
                      {m.clinicianId && <div className="muted small">{m.toAddress}</div>}
                    </td>
                    <td>
                      <MessageStatusBadge message={m} />
                    </td>
                    <td className="nowrap">{formatDateTime(m.queuedTimestamp)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={messages.data.totalPages} onPage={(p) => set('page', String(p))} />
        </>
      )}
      {open && <MessageDialog message={open} onClose={() => setOpen(null)} />}
    </>
  )
}
