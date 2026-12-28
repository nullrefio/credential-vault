import { useState, type FormEvent } from 'react'
import { Dialog, Empty, ErrorNotice, Field, fieldError, Pager } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { useToast } from '../Toast'
import { ChannelGlyph, MessageDialog, MessageStatusBadge, messageHeadline, sendSummary } from './MessageParts'
import { formatDateTime, typeLabel } from '../../lib/format'
import { useCredentials, useMessages, useSendMessage } from '../../lib/queries'
import { MESSAGE_KIND } from '../../lib/status'
import type { Message, MessageChannel } from '../../lib/types'

const PAGE_SIZE = 15

/** Every email and text to this clinician, newest first, with a button to send one more. */
export function MessagesSection({ clinicianId, canSend }: { clinicianId: string; canSend: boolean }) {
  const [page, setPage] = useState(1)
  const messages = useMessages({ clinicianId, pageNumber: page, pageSize: PAGE_SIZE, order: 'queuedTimestamp,desc' })
  const [open, setOpen] = useState<Message | null>(null)
  const [sending, setSending] = useState(false)

  return (
    <section aria-labelledby="messages-heading">
      <div className="row between">
        <h2 id="messages-heading">Messages</h2>
        {canSend && (
          <button type="button" className="btn primary" onClick={() => setSending(true)}>
            Send a message
          </button>
        )}
      </div>

      {messages.isPending || messages.isPlaceholderData ? (
        <SkeletonTable
          rows={4}
          label="Loading messages"
          columns={[{ header: '', cell: 'badge' }, { header: 'Message', cell: 'two-line' }, { header: 'Status', cell: 'badge' }, { header: 'Queued', cell: 'date' }]}
        />
      ) : messages.isError ? (
        <ErrorNotice error={messages.error} onRetry={() => messages.refetch()} />
      ) : messages.data.items.length === 0 ? (
        <Empty>Nothing has been sent to this clinician yet.</Empty>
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
                      <div className="muted small">
                        {MESSAGE_KIND[m.kind]} &middot; to {m.toAddress}
                      </div>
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
          <Pager page={page} totalPages={messages.data.totalPages} onPage={setPage} />
        </>
      )}

      {open && <MessageDialog message={open} onClose={() => setOpen(null)} />}
      {sending && <SendDialog clinicianId={clinicianId} onClose={() => setSending(false)} />}
    </section>
  )
}

function SendDialog({ clinicianId, onClose }: { clinicianId: string; onClose: () => void }) {
  const send = useSendMessage()
  const toast = useToast()
  const credentials = useCredentials({ clinicianFilter: clinicianId, pageSize: 100, order: 'expiryDate,asc' })
  const dated = (credentials.data?.items ?? []).filter((c) => c.expiryDate)
  const [kind, setKind] = useState<'reminder' | 'free'>('reminder')
  const [credentialId, setCredentialId] = useState('')
  const [subject, setSubject] = useState('')
  const [body, setBody] = useState('')
  const [channels, setChannels] = useState<MessageChannel[]>(['Email'])

  const toggle = (channel: MessageChannel) =>
    setChannels((current) => (current.includes(channel) ? current.filter((c) => c !== channel) : [...current, channel]))
  const ready = channels.length > 0 && (kind === 'reminder' ? !!credentialId : body.trim().length > 0 && subject.trim().length > 0)

  function submit(event: FormEvent) {
    event.preventDefault()
    send.mutate(
      kind === 'reminder'
        ? { clinicianId, templateKey: 'renewal-reminder', credentialId, channels }
        : { clinicianId, subject: subject.trim(), body: body.trim(), channels },
      {
        onSuccess: (result) => {
          toast(sendSummary(result))
          onClose()
        },
      },
    )
  }

  return (
    <Dialog title="Send a message" onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <fieldset className="field">
          <legend>What to send</legend>
          <label className="row">
            <input type="radio" name="kind" checked={kind === 'reminder'} onChange={() => setKind('reminder')} />
            A renewal reminder for a credential
          </label>
          <label className="row">
            <input type="radio" name="kind" checked={kind === 'free'} onChange={() => setKind('free')} />
            A message I write
          </label>
        </fieldset>

        {kind === 'reminder' ? (
          <Field label="Credential" error={fieldError(send.error, 'credentialId')} hint="Only credentials with an expiry date can have a reminder.">
            {(props) => (
              <select {...props} value={credentialId} onChange={(e) => setCredentialId(e.target.value)} required>
                <option value="">Choose a credential</option>
                {dated.map((c) => (
                  <option key={c.credentialId} value={c.credentialId}>
                    {typeLabel(c.type)}
                    {c.issuingState ? ` (${c.issuingState})` : ''} {c.number ?? ''}
                  </option>
                ))}
              </select>
            )}
          </Field>
        ) : (
          <>
            <Field label="Subject" error={fieldError(send.error, 'subject')} hint="Shown on an email. A text does not use it.">
              {(props) => <input {...props} type="text" value={subject} maxLength={300} onChange={(e) => setSubject(e.target.value)} />}
            </Field>
            <Field label="Message" error={fieldError(send.error, 'body')}>
              {(props) => <textarea {...props} rows={6} value={body} maxLength={2000} onChange={(e) => setBody(e.target.value)} />}
            </Field>
          </>
        )}

        <fieldset className="field">
          <legend>Send as</legend>
          <label className="row">
            <input type="checkbox" checked={channels.includes('Email')} onChange={() => toggle('Email')} />
            Email
          </label>
          <label className="row">
            <input type="checkbox" checked={channels.includes('Sms')} onChange={() => toggle('Sms')} />
            Text (only if they agreed to texts)
          </label>
        </fieldset>

        {send.error ? <ErrorNotice error={send.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={send.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={send.isPending || !ready}>
            {send.isPending ? 'Sending…' : 'Send'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
