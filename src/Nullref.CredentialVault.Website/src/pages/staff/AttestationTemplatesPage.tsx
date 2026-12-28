import { useState } from 'react'
import { Dialog, Empty, ErrorNotice, Field, fieldError, PageHead } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import {
  useAttestationTemplates,
  useChecklistTemplates,
  useSaveAttestationTemplate,
} from '../../lib/queries'
import type { AttestationTemplate } from '../../lib/types'

/** Admin: the statements clinicians sign and the checklists they fill in. New wording on a statement asks everyone to sign again. */
export default function AttestationTemplatesPage() {
  const templates = useAttestationTemplates()
  const checklists = useChecklistTemplates()
  const [editing, setEditing] = useState<AttestationTemplate | 'new' | null>(null)

  return (
    <>
      <PageHead
        title="Statements and checklists"
        subtitle="The statements clinicians sign (HIPAA, bloodborne pathogens, fire safety, orientation, code of conduct) and the skills checklists they rate themselves on. Changing a statement's wording asks every clinician to sign it again."
        actions={
          <button type="button" className="btn primary" onClick={() => setEditing('new')}>
            Add a statement
          </button>
        }
      />
      <h2>Statements</h2>
      {templates.isPending ? (
        <SkeletonTable
          rows={5}
          label="Loading statements"
          columns={[
            { header: 'Statement' },
            { header: 'Version' },
            { header: 'Valid for' },
            { header: 'Active', cell: 'badge' },
            { header: '', cell: 'actions' },
          ]}
        />
      ) : templates.isError ? (
        <ErrorNotice error={templates.error} onRetry={() => templates.refetch()} />
      ) : (templates.data?.items ?? []).length === 0 ? (
        <Empty>No statements yet.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Statements</caption>
            <thead>
              <tr>
                <th scope="col">Statement</th>
                <th scope="col">Version</th>
                <th scope="col">Valid for</th>
                <th scope="col">Active</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {templates.data?.items.map((t) => (
                <tr key={t.attestationTemplateId}>
                  <td>{t.name}</td>
                  <td>{t.version}</td>
                  <td>{t.validityMonths ? `${t.validityMonths} months` : 'No expiry'}</td>
                  <td>{t.isActive ? 'Yes' : 'Retired'}</td>
                  <td>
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

      <h2>Skills checklists</h2>
      {checklists.isPending ? (
        <SkeletonTable
          rows={4}
          label="Loading checklists"
          columns={[
            { header: 'Checklist' },
            { header: 'Profession' },
            { header: 'Skills' },
            { header: 'Version' },
          ]}
        />
      ) : checklists.isError ? (
        <ErrorNotice error={checklists.error} onRetry={() => checklists.refetch()} />
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Skills checklists</caption>
            <thead>
              <tr>
                <th scope="col">Checklist</th>
                <th scope="col">Profession</th>
                <th scope="col">Skills</th>
                <th scope="col">Version</th>
              </tr>
            </thead>
            <tbody>
              {checklists.data?.items.map((t) => (
                <tr key={t.checklistTemplateId}>
                  <td>{t.name}</td>
                  <td>{t.profession}</td>
                  <td>{t.itemCount}</td>
                  <td>{t.version}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editing && (
        <EditDialog
          template={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  )
}

function EditDialog({
  template,
  onClose,
}: {
  template: AttestationTemplate | null
  onClose: () => void
}) {
  const save = useSaveAttestationTemplate()
  const [name, setName] = useState(template?.name ?? '')
  const [body, setBody] = useState(template?.body ?? '')
  const [months, setMonths] = useState(
    template?.validityMonths ? String(template.validityMonths) : '',
  )
  const [active, setActive] = useState(template?.isActive ?? true)

  return (
    <Dialog title={template ? `Edit ${template.name}` : 'Add a statement'} onClose={onClose} wide>
      <form
        onSubmit={(event) => {
          event.preventDefault()
          save.mutate(
            {
              attestationTemplateId: template?.attestationTemplateId ?? null,
              name,
              body,
              validityMonths: months.trim() === '' ? null : Number(months),
              isActive: active,
            },
            { onSuccess: onClose },
          )
        }}
      >
        <Field label="Name" error={fieldError(save.error, 'name')}>
          {(f) => (
            <input
              {...f}
              type="text"
              value={name}
              maxLength={150}
              onChange={(e) => setName(e.target.value)}
            />
          )}
        </Field>
        <Field
          label="Statement"
          hint="The words the clinician reads and agrees to."
          error={fieldError(save.error, 'body')}
        >
          {(f) => (
            <textarea
              {...f}
              rows={10}
              maxLength={6000}
              value={body}
              onChange={(e) => setBody(e.target.value)}
            />
          )}
        </Field>
        <Field
          label="Valid for (months)"
          hint="Leave empty if it does not expire."
          error={fieldError(save.error, 'validityMonths')}
        >
          {(f) => (
            <input
              {...f}
              type="number"
              min={1}
              max={120}
              value={months}
              onChange={(e) => setMonths(e.target.value)}
            />
          )}
        </Field>
        <label className="row">
          <input type="checkbox" checked={active} onChange={(e) => setActive(e.target.checked)} />
          Active (clinicians are asked to sign it)
        </label>
        {template && (
          <p className="muted small">
            If you change the wording, everyone who signed an earlier version is asked to sign
            again.
          </p>
        )}
        {save.error ? <ErrorNotice error={save.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={save.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={save.isPending}>
            {save.isPending ? 'Saving…' : 'Save'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
