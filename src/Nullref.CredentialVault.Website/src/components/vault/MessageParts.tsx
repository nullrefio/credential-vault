import { StatusBadge } from '../StatusBadge'
import { Dialog } from '../ui'
import { IconMail, IconText } from '../icons'
import { formatDateTime } from '../../lib/format'
import { MESSAGE_CHANNEL, MESSAGE_KIND, MESSAGE_STATUS } from '../../lib/status'
import type { Message, MessageSendResult } from '../../lib/types'

export function ChannelGlyph({ channel }: { channel: Message['channel'] }) {
  return (
    <span className="msg-glyph" title={MESSAGE_CHANNEL[channel]}>
      {channel === 'Sms' ? <IconText /> : <IconMail />}
      <span className="visually-hidden">{MESSAGE_CHANNEL[channel]}</span>
    </span>
  )
}

export function MessageStatusBadge({ message }: { message: Pick<Message, 'status' | 'error'> }) {
  return (
    <>
      <StatusBadge display={MESSAGE_STATUS[message.status]} />
      {message.error && (message.status === 'Failed' || message.status === 'Bounced' || message.status === 'Queued') && (
        <div className="muted small">{message.error}</div>
      )}
    </>
  )
}

/** The first line of what was sent: an email's subject, or the start of a text. */
export function messageHeadline(message: Message): string {
  const text = message.channel === 'Email' ? message.subject : message.body
  const line = (text ?? '').trim().split('\n')[0]
  return line.length > 90 ? `${line.slice(0, 87)}…` : line || MESSAGE_KIND[message.kind]
}

/** One message as the recipient saw it: an email on paper, a text in a bubble. */
export function MessageDialog({ message, onClose }: { message: Message; onClose: () => void }) {
  const sms = message.channel === 'Sms'
  return (
    <Dialog title={sms ? 'Text message' : (message.subject ?? 'Email')} onClose={onClose} wide>
      <div className="msg-meta">
        To {message.toAddress}
        {message.clinicianName ? ` (${message.clinicianName})` : ''} &middot; {MESSAGE_KIND[message.kind]} &middot; queued {formatDateTime(message.queuedTimestamp)}
        {message.sentTimestamp ? ` · sent ${formatDateTime(message.sentTimestamp)}` : ''}
        {message.deliveredTimestamp ? ` · delivered ${formatDateTime(message.deliveredTimestamp)}` : ''}
      </div>
      <p>
        <MessageStatusBadge message={message} />
      </p>
      {message.body ? (
        <div className={sms ? 'msg-bubble sms' : 'msg-bubble'}>{message.body}</div>
      ) : (
        <p className="muted">The text of this message is no longer kept.</p>
      )}
      <div className="dialog-actions">
        <button type="button" className="btn" onClick={onClose}>
          Close
        </button>
      </div>
    </Dialog>
  )
}

/** "Email sent to dana@example.com", "Text not sent: they have not agreed to texts". One line per channel, for the toast. */
export function sendSummary(result: MessageSendResult): string[] {
  return (result.channels ?? []).map((c) => {
    const what = c.channel === 'Sms' ? 'Text' : 'Email'
    return c.outcome === 'Queued'
      ? `${what} sent to ${c.to}`
      : `${what} not sent${c.reason ? `: ${c.reason.replace(/\.$/, '').replace(/^./, (x) => x.toLowerCase())}` : ''}`
  })
}
