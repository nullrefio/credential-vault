import { useState } from 'react'
import { CredentialStatusBadge, StatusBadge } from '../StatusBadge'
import { ConfirmDialog, Dialog, Empty, ErrorNotice, Field, fieldError, useSubmitOnce } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { CredentialFormDialog } from './CredentialFormDialog'
import { HEALTH_GROUPS, HEALTH_RESULT_LABELS, HEALTH_RESULT_TONE, HEALTH_TYPES, SCREENING_STEPS, sourceLabel } from '../../lib/status'
import { formatDate, formatDateTime } from '../../lib/format'
import { useCancelScreeningOrder, useCreateScreeningOrder, useCredentials, useFcraDisclosure, useRefreshWhenScreeningFinishes, useScreeningOrders } from '../../lib/queries'
import type { Credential, ScreeningKind, ScreeningOrder } from '../../lib/types'

export interface HealthSectionProps {
  clinicianId: string
  clinicianName: string
  /** The clinician's own page: they add their own records and see where an order stands, but cannot place one. */
  self?: boolean
  canOrder?: boolean
  canAdd: boolean
  canEdit: boolean
}

const KIND_LABEL: Record<ScreeningKind, string> = { Unknown: 'Screening', BackgroundCheck: 'Background check', DrugScreen: 'Drug screen' }

/**
 * Health and screening items for one clinician, grouped by kind. A seat that may not see health results gets the status and the fact
 * that an item is on file, never the result, date, number or issuer (the API removes them and marks the row restricted).
 */
export function HealthSection(props: HealthSectionProps) {
  const credentials = useCredentials({ clinicianFilter: props.clinicianId, typeFilter: [...HEALTH_TYPES], pageSize: 100, order: 'type,asc' })
  const orders = useScreeningOrders(props.clinicianId)
  useRefreshWhenScreeningFinishes(orders.data?.items)
  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState<Credential | null>(null)
  const [ordering, setOrdering] = useState<ScreeningKind | null>(null)

  const items = credentials.data?.items ?? []

  return (
    <section aria-labelledby="health-heading">
      <div className="row between">
        <h2 id="health-heading">Health &amp; screening</h2>
        <div className="row">
          {props.canOrder && (
            <>
              <button type="button" className="btn" onClick={() => setOrdering('BackgroundCheck')}>
                Order background check
              </button>
              <button type="button" className="btn" onClick={() => setOrdering('DrugScreen')}>
                Order drug screen
              </button>
            </>
          )}
          {props.canAdd && (
            <button type="button" className="btn primary" onClick={() => setAdding(true)}>
              {props.self ? 'Upload your record' : 'Add a record'}
            </button>
          )}
        </div>
      </div>

      <ScreeningOrders orders={orders.data?.items ?? []} loading={orders.isPending} error={orders.isError ? orders.error : null} canCancel={!!props.canOrder} />

      {credentials.isPending ? (
        <SkeletonTable
          rows={4}
          label="Loading health records"
          columns={[{ header: 'Item' }, { header: 'Result' }, { header: 'Date', cell: 'date' }, { header: 'Expires', cell: 'date' }, { header: 'Status', cell: 'badge' }, { header: '', cell: 'actions' }]}
        />
      ) : credentials.isError ? (
        <ErrorNotice error={credentials.error} onRetry={() => credentials.refetch()} />
      ) : items.length === 0 ? (
        <Empty>No health or screening records on file yet.</Empty>
      ) : (
        HEALTH_GROUPS.map((group) => {
          const rows = items.filter((c) => c.type === group.type)
          if (rows.length === 0) return null
          return (
            <div key={group.type} className="health-group">
              <h3>{group.heading}</h3>
              <div className="table-wrap">
                <table className="data">
                  <caption className="visually-hidden">
                    {group.heading} for {props.clinicianName}
                  </caption>
                  <thead>
                    <tr>
                      <th scope="col">Item</th>
                      <th scope="col">Result</th>
                      <th scope="col">Date</th>
                      <th scope="col">Expires</th>
                      <th scope="col">Status</th>
                      <th scope="col">Evidence</th>
                      <th scope="col">
                        <span className="visually-hidden">Actions</span>
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((c) => (
                      <tr key={c.credentialId}>
                        <td>{c.subType ?? group.heading}</td>
                        <td>
                          {c.isRestricted ? (
                            <span className="muted">On file</span>
                          ) : c.result && c.result !== 'Unknown' ? (
                            <StatusBadge display={{ label: HEALTH_RESULT_LABELS[c.result], tone: HEALTH_RESULT_TONE[c.result], glyph: c.result === 'Clear' ? '✓' : '•' }} />
                          ) : (
                            '—'
                          )}
                        </td>
                        <td className="nowrap">{c.isRestricted ? '—' : formatDate(c.resultDate)}</td>
                        <td className="nowrap">{formatDate(c.expiryDate)}</td>
                        <td>
                          <CredentialStatusBadge status={c.status} />
                        </td>
                        <td>{c.isRestricted ? '—' : c.latestCheckSource ? sourceLabel(c.latestCheckSource) : 'Document'}</td>
                        <td className="actions">
                          {props.canEdit && !c.isRestricted && (
                            <button type="button" className="btn small" onClick={() => setEditing(c)}>
                              Edit
                            </button>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )
        })
      )}

      {adding && <CredentialFormDialog clinicianId={props.clinicianId} types={HEALTH_TYPES} onClose={() => setAdding(false)} />}
      {editing && <CredentialFormDialog clinicianId={props.clinicianId} credential={editing} onClose={() => setEditing(null)} />}
      {ordering && <OrderDialog clinicianId={props.clinicianId} clinicianName={props.clinicianName} kind={ordering} onClose={() => setOrdering(null)} />}
    </section>
  )
}

/** Orders with a live timeline: the list asks again every few seconds while one is open, so the steps tick over by themselves. */
function ScreeningOrders({ orders, loading, error, canCancel }: { orders: ScreeningOrder[]; loading: boolean; error: unknown; canCancel: boolean }) {
  const cancel = useCancelScreeningOrder()
  const [cancelling, setCancelling] = useState<ScreeningOrder | null>(null)
  if (loading || orders.length === 0) return error ? <ErrorNotice error={error} /> : null

  return (
    <div className="screening-orders" aria-label="Screening orders">
      <h3>Screening orders</h3>
      <ul className="plain-list">
        {orders.map((o) => (
          <li key={o.screeningOrderId} className="screening-order">
            <div className="row between">
              <strong>
                {KIND_LABEL[o.kind]} <span className="muted small">&middot; {o.vendor} &middot; ordered {formatDateTime(o.orderedTimestamp)}</span>
              </strong>
              {canCancel && o.status !== 'Complete' && o.status !== 'Cancelled' && (
                <button type="button" className="btn small" onClick={() => setCancelling(o)}>
                  Cancel order
                </button>
              )}
            </div>
            {o.status === 'Cancelled' ? (
              <p className="muted">Cancelled.</p>
            ) : (
              <ol className="steps" aria-label={`${KIND_LABEL[o.kind]} progress`}>
                {SCREENING_STEPS.map((step, index) => {
                  const at = SCREENING_STEPS.findIndex((s) => s.status === o.status)
                  const state = index < at || o.status === 'Complete' ? 'done' : index === at ? 'current' : 'todo'
                  return (
                    <li key={step.status} className={`step ${state}`} aria-current={state === 'current' ? 'step' : undefined}>
                      {state === 'done' ? '✓ ' : ''}
                      {step.label}
                      {step.status === 'Complete' && o.status === 'Complete' && o.outcome && o.outcome !== 'Unknown' ? ` · ${HEALTH_RESULT_LABELS[o.outcome]}` : ''}
                    </li>
                  )
                })}
              </ol>
            )}
          </li>
        ))}
      </ul>
      {cancelling && (
        <ConfirmDialog
          title="Cancel this order?"
          consequence={<>The {KIND_LABEL[cancelling.kind].toLowerCase()} stops with the vendor and nothing is recorded. You can order it again afterwards.</>}
          confirmLabel="Cancel order"
          busy={cancel.isPending}
          error={cancel.error}
          onClose={() => {
            cancel.reset()
            setCancelling(null)
          }}
          onConfirm={() => cancel.mutate(cancelling.screeningOrderId, { onSuccess: () => setCancelling(null) })}
        />
      )}
    </div>
  )
}

function OrderDialog({ clinicianId, clinicianName, kind, onClose }: { clinicianId: string; clinicianName: string; kind: ScreeningKind; onClose: () => void }) {
  const once = useSubmitOnce()
  const create = useCreateScreeningOrder()
  const [pkg, setPkg] = useState('')
  const [authorized, setAuthorized] = useState(false)
  const isBackground = kind === 'BackgroundCheck'
  const disclosure = useFcraDisclosure(clinicianId, isBackground)
  const signed = !!disclosure.data?.signature
  const waiting = isBackground && disclosure.isPending

  return (
    <Dialog title={`Order ${KIND_LABEL[kind].toLowerCase()}`} onClose={onClose}>
      <form
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          once((done) =>
            create.mutate({ clinicianId, kind, package: pkg.trim() === '' ? null : pkg.trim(), authorizationOnFile: signed ? false : authorized }, { onSuccess: onClose, onSettled: done }),
          )
        }}
      >
        <p>
          The screening vendor invites {clinicianName} by email and text. The result comes back here on its own; the report itself stays with the vendor.
        </p>
        <Field label="Package" hint="Leave empty for the agency's usual package." error={fieldError(create.error, 'package')}>
          {(props) => <input {...props} type="text" value={pkg} maxLength={100} onChange={(e) => setPkg(e.target.value)} />}
        </Field>
        {isBackground && signed && (
          <p role="status">
            {clinicianName} signed the background check disclosure and authorization on {formatDateTime(disclosure.data?.signature?.signedTimestamp)}. It is linked to this order.
          </p>
        )}
        {isBackground && !signed && !waiting && (
          <>
            <p className="muted small">
              {clinicianName} has not signed the disclosure in the app. They can sign it from their own page, or you can confirm a signed paper copy is on file.
            </p>
            <label className="row">
              <input type="checkbox" checked={authorized} onChange={(e) => setAuthorized(e.target.checked)} />
              {clinicianName}&rsquo;s signed disclosure and authorization to run a background check is on file (paper copy)
            </label>
            {fieldError(create.error, 'authorizationOnFile') && <p className="field-error">{fieldError(create.error, 'authorizationOnFile')}</p>}
          </>
        )}
        {create.error ? <ErrorNotice error={create.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={create.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={create.isPending || waiting || (isBackground && !signed && !authorized)}>
            {create.isPending ? 'Ordering…' : 'Place order'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
