import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { Dialog, Empty, ErrorNotice, Field, fieldError, PageHead } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { StatusBadge } from '../../components/StatusBadge'
import { useToast } from '../../components/Toast'
import { MESSAGE_CHANNEL } from '../../lib/status'
import { useMessageTemplates, usePreviewMessageTemplate, useUpdateMessageTemplate } from '../../lib/queries'
import type { MessageTemplate } from '../../lib/types'

/** Admin: the words of every message. The key and the placeholders a template may use are fixed; only the text changes. */
export default function TemplatesPage() {
  const templates = useMessageTemplates()
  const [editing, setEditing] = useState<MessageTemplate | null>(null)

  return (
    <>
      <PageHead
        title="Message templates"
        subtitle="The wording of every email and text. Placeholders such as {{credential}} are filled in when a message is sent."
        actions={
          <>
            <Link className="btn" to="/staff/settings/health-items">
              Health item types
            </Link>{' '}
            <Link className="btn" to="/staff/settings/attestations">
              Statements and checklists
            </Link>
          </>
        }
      />
      {templates.isPending ? (
        <SkeletonTable
          rows={8}
          label="Loading templates"
          columns={[{ header: 'Template', cell: 'two-line' }, { header: 'Channel' }, { header: 'State', cell: 'badge' }, { header: '', cell: 'actions' }]}
        />
      ) : templates.isError ? (
        <ErrorNotice error={templates.error} onRetry={() => templates.refetch()} />
      ) : templates.data.items.length === 0 ? (
        <Empty>No templates.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">Template</th>
                <th scope="col">Channel</th>
                <th scope="col">State</th>
                <th scope="col">
                  <span className="visually-hidden">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {templates.data.items.map((t) => (
                <tr key={t.templateId}>
                  <td>
                    <strong className="mono">{t.key}</strong>
                    <div className="muted small">{t.description}</div>
                  </td>
                  <td>{MESSAGE_CHANNEL[t.channel]}</td>
                  <td>
                    <StatusBadge display={t.isActive ? { label: 'In use', tone: 'good', glyph: '✓' } : { label: 'Switched off', tone: 'neutral', glyph: '○' }} />
                  </td>
                  <td className="actions">
                    <button type="button" className="btn small" onClick={() => setEditing(t)}>
                      Edit
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {editing && <EditDialog template={editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function EditDialog({ template, onClose }: { template: MessageTemplate; onClose: () => void }) {
  const update = useUpdateMessageTemplate()
  const preview = usePreviewMessageTemplate()
  const toast = useToast()
  const [subject, setSubject] = useState(template.subject ?? '')
  const [body, setBody] = useState(template.body)
  const [isActive, setIsActive] = useState(template.isActive)
  const email = template.channel === 'Email'
  const { mutate: runPreview } = preview

  // The preview follows what is typed, a moment after the typing stops.
  useEffect(() => {
    const timer = window.setTimeout(() => runPreview({ templateId: template.templateId, subject: email ? subject : null, body, sendToMe: false }), 400)
    return () => window.clearTimeout(timer)
  }, [runPreview, template.templateId, email, subject, body])

  function save(event: FormEvent) {
    event.preventDefault()
    update.mutate({ templateId: template.templateId, subject: email ? subject.trim() : null, body: body.trim(), isActive }, { onSuccess: onClose })
  }

  function sendTest() {
    preview.mutate(
      { templateId: template.templateId, subject: email ? subject : null, body, sendToMe: true },
      { onSuccess: (result) => (result.sent ? toast('Test email sent to you') : toast('Test was not sent: texts cannot be sent as a test')) },
    )
  }

  return (
    <Dialog title={`Edit ${template.key} (${MESSAGE_CHANNEL[template.channel]})`} onClose={onClose} wide>
      <form onSubmit={save} noValidate>
        <div className="split">
          <div>
            {email && (
              <Field label="Subject" error={fieldError(update.error, 'subject')}>
                {(props) => <input {...props} type="text" value={subject} maxLength={300} onChange={(e) => setSubject(e.target.value)} />}
              </Field>
            )}
            <Field
              label="Text"
              error={fieldError(update.error, 'body')}
              hint={`You can use: ${(template.placeholders ?? []).map((p) => `{{${p}}}`).join(' ')}`}
            >
              {(props) => <textarea {...props} rows={12} value={body} maxLength={4000} onChange={(e) => setBody(e.target.value)} />}
            </Field>
            <label className="row">
              <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
              In use (switch off to stop sending this message)
            </label>
          </div>
          <div aria-live="polite">
            <h3>Preview</h3>
            {preview.isError ? (
              <ErrorNotice error={preview.error} />
            ) : preview.data ? (
              <>
                {preview.data.subject && <p><strong>{preview.data.subject}</strong></p>}
                <div className={email ? 'msg-bubble' : 'msg-bubble sms'}>{preview.data.body}</div>
              </>
            ) : (
              <p className="muted">Working out the preview…</p>
            )}
            <p className="muted small">Sample values are used for the details.</p>
          </div>
        </div>
        {update.error ? <ErrorNotice error={update.error} /> : null}
        <div className="dialog-actions">
          {email && (
            <button type="button" className="btn" onClick={sendTest} disabled={preview.isPending || !body.trim()}>
              Send me a test
            </button>
          )}
          <button type="button" className="btn" onClick={onClose} disabled={update.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={update.isPending || !body.trim()}>
            {update.isPending ? 'Saving…' : 'Save'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
