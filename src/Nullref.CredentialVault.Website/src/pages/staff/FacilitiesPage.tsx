import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { Dialog, Empty, ErrorNotice, Field, fieldError, PageHead, Pager, useSubmitOnce } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { textOrNull } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useCreateFacility, useFacilities, useUpdateFacility } from '../../lib/queries'
import type { Facility, VmsKind } from '../../lib/types'

const PAGE_SIZE = 25

export const VMS_LABEL: Record<VmsKind, string> = { Unknown: 'Unknown', None: 'None', Generic: 'Vendor management system' }

/** The facilities the agency places clinicians at. */
export default function FacilitiesPage() {
  const me = useMe()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? '1') || 1
  const [adding, setAdding] = useState(false)
  const facilities = useFacilities({ pageNumber: page, pageSize: PAGE_SIZE, order: 'name,asc' })

  return (
    <>
      <PageHead
        title="Facilities"
        subtitle="Each facility has its own requirement sets."
        actions={
          can(me, 'FacilityEdit') && (
            <button type="button" className="btn primary" onClick={() => setAdding(true)}>
              Add a facility
            </button>
          )
        }
      />
      {facilities.isPending || facilities.isPlaceholderData ? (
        <SkeletonTable rows={6} label="Loading facilities" columns={[{ header: 'Facility' }, { header: 'State' }, { header: 'Requirement sets' }, { header: 'VMS' }]} />
      ) : facilities.isError ? (
        <ErrorNotice error={facilities.error} onRetry={() => facilities.refetch()} />
      ) : facilities.data.items.length === 0 ? (
        <Empty>No facilities yet.</Empty>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th scope="col">Facility</th>
                  <th scope="col">State</th>
                  <th scope="col">Requirement sets</th>
                  <th scope="col">VMS</th>
                </tr>
              </thead>
              <tbody>
                {facilities.data.items.map((f) => (
                  <tr key={f.facilityId}>
                    <td>
                      <Link to={`/staff/facilities/${f.facilityId}`}>{f.name}</Link>
                      {!f.isActive && <div className="muted small">Inactive</div>}
                      {f.city && <div className="muted small">{f.city}</div>}
                    </td>
                    <td>{f.state}</td>
                    <td>{f.requirementSetCount}</td>
                    <td>{VMS_LABEL[f.vmsKind]}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={page}
            totalPages={facilities.data.totalPages}
            onPage={(p) => setParams(new URLSearchParams({ page: String(p) }), { replace: true })}
          />
        </>
      )}
      {adding && <FacilityDialog onClose={() => setAdding(false)} onSaved={(f) => navigate(`/staff/facilities/${f.facilityId}`)} />}
    </>
  )
}

export function FacilityDialog({ facility, onClose, onSaved }: { facility?: Facility; onClose: () => void; onSaved?: (f: Facility) => void }) {
  const once = useSubmitOnce()
  const create = useCreateFacility()
  const update = useUpdateFacility()
  const editing = facility !== undefined
  const mutation = editing ? update : create
  const [name, setName] = useState(facility?.name ?? '')
  const [city, setCity] = useState(facility?.city ?? '')
  const [state, setState] = useState(facility?.state ?? '')
  const [vms, setVms] = useState<VmsKind>(facility?.vmsKind ?? 'None')
  const [code, setCode] = useState(facility?.vmsFacilityCode ?? '')
  const [isActive, setIsActive] = useState(facility?.isActive ?? true)

  function submit(event: FormEvent) {
    event.preventDefault()
    const common = {
      name: name.trim(),
      city: textOrNull(city),
      state: state.trim().toUpperCase(),
      vmsKind: vms,
      vmsFacilityCode: vms === 'None' ? null : textOrNull(code),
    }
    const done = (saved: Facility) => {
      onSaved?.(saved)
      onClose()
    }
    if (facility) once((release) => update.mutate({ facilityId: facility.facilityId, isActive, ...common }, { onSuccess: done, onSettled: release }))
    else once((release) => create.mutate(common, { onSuccess: done, onSettled: release }))
  }

  return (
    <Dialog title={editing ? 'Edit facility' : 'Add a facility'} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <Field label="Name" error={fieldError(mutation.error, 'name')}>
          {(props) => <input {...props} type="text" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} />}
        </Field>
        <div className="form-grid">
          <Field label="City" error={fieldError(mutation.error, 'city')}>
            {(props) => <input {...props} type="text" maxLength={100} value={city} onChange={(e) => setCity(e.target.value)} />}
          </Field>
          <Field label="State" hint="Two letters." error={fieldError(mutation.error, 'state')}>
            {(props) => <input {...props} type="text" maxLength={2} value={state} onChange={(e) => setState(e.target.value)} />}
          </Field>
          <Field label="Vendor management system" error={fieldError(mutation.error, 'vmsKind')}>
            {(props) => (
              <select {...props} value={vms} onChange={(e) => setVms(e.target.value as VmsKind)}>
                <option value="None">{VMS_LABEL.None}</option>
                <option value="Generic">{VMS_LABEL.Generic}</option>
              </select>
            )}
          </Field>
          {vms !== 'None' && (
            <Field label="Facility code in the VMS" error={fieldError(mutation.error, 'vmsFacilityCode')}>
              {(props) => <input {...props} type="text" maxLength={100} value={code} onChange={(e) => setCode(e.target.value)} />}
            </Field>
          )}
        </div>
        {editing && (
          <label className="row">
            <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
            Active
          </label>
        )}
        {mutation.error ? <ErrorNotice error={mutation.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={mutation.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={mutation.isPending}>
            {mutation.isPending ? 'Saving…' : editing ? 'Save changes' : 'Add facility'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
