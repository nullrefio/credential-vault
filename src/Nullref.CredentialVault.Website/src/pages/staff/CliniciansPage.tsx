import { useEffect, useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Dialog, Empty, ErrorNotice, Field, PageHead, Pager, fieldError, useSubmitOnce } from '../../components/ui'
import { SkeletonTable } from '../../components/Skeleton'
import { useMe } from '../../auth/auth'
import { fullName, textOrNull } from '../../lib/format'
import { can } from '../../lib/permissions'
import { useBrands, useClinicians, useCreateClinician } from '../../lib/queries'

const PAGE_SIZE = 25

export default function CliniciansPage() {
  const me = useMe()
  const brands = useBrands()
  const [params, setParams] = useSearchParams()
  const [adding, setAdding] = useState(false)

  const search = params.get('search') ?? ''
  const brand = params.get('brand') ?? ''
  const page = Number(params.get('page') ?? '1') || 1
  const includeInactive = params.get('inactive') === '1'

  // The box keeps what was typed; the address (and so the request) follows once typing pauses.
  const [typed, setTyped] = useState<string | null>(null)
  const shown = typed ?? search
  useEffect(() => {
    if (typed === null) return
    const timer = window.setTimeout(() => {
      set('search', typed)
      setTyped(null)
    }, 300)
    return () => window.clearTimeout(timer)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [typed])

  const clinicians = useClinicians({
    search: search || undefined,
    brandFilter: brand ? [brand] : undefined,
    isActiveFilter: includeInactive ? undefined : true,
    pageNumber: page,
    pageSize: PAGE_SIZE,
    order: 'lastName,asc',
  })

  function set(key: string, value: string) {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    if (key !== 'page') next.delete('page')
    setParams(next, { replace: true })
  }

  return (
    <>
      <PageHead
        title="Clinicians"
        actions={
          can(me, 'ClinicianEdit') ? (
            <button type="button" className="btn primary" onClick={() => setAdding(true)}>
              Add a clinician
            </button>
          ) : null
        }
      />
      <div className="row filters">
        <label>
          <span className="visually-hidden">Search clinicians</span>
          <input type="search" placeholder="Name, NPI or email" value={shown} onChange={(e) => setTyped(e.target.value)} />
        </label>
        <label>
          <span className="visually-hidden">Brand</span>
          <select value={brand} onChange={(e) => set('brand', e.target.value)}>
            <option value="">All brands</option>
            {(brands.data?.items ?? []).map((b) => (
              <option key={b.brandId} value={b.brandId}>
                {b.name}
              </option>
            ))}
          </select>
        </label>
        <label className="row">
          <input type="checkbox" checked={includeInactive} onChange={(e) => set('inactive', e.target.checked ? '1' : '')} />
          Include inactive clinicians
        </label>
      </div>

      {clinicians.isPending || clinicians.isPlaceholderData ? (
        <SkeletonTable
          rows={10}
          label="Loading clinicians"
          columns={[{ header: 'Name' }, { header: 'Profession' }, { header: 'NPI', cell: 'mono' }, { header: 'Brand' }, { header: 'Email' }]}
        />
      ) : clinicians.isError ? (
        <ErrorNotice error={clinicians.error} onRetry={() => clinicians.refetch()} />
      ) : clinicians.data.items.length === 0 ? (
        <>
          <Empty>No clinicians match.</Empty>
          <Pager page={page} totalPages={clinicians.data.totalPages} onPage={(p) => set('page', String(p))} />
        </>
      ) : (
        <>
          <div className="table-wrap">
            <table className="data">
              <thead>
                <tr>
                  <th scope="col">Name</th>
                  <th scope="col">Profession</th>
                  <th scope="col">NPI</th>
                  <th scope="col">Brand</th>
                  <th scope="col">Email</th>
                </tr>
              </thead>
              <tbody>
                {clinicians.data.items.map((c) => (
                  <tr key={c.clinicianId}>
                    <td>
                      <Link to={`/staff/clinicians/${c.clinicianId}`}>{fullName(c.firstName, c.lastName) || c.email}</Link>
                    </td>
                    <td>{c.profession ?? '\u2014'}</td>
                    <td className="mono">{c.npi ?? '\u2014'}</td>
                    <td>{c.brand}</td>
                    <td>{c.email}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={clinicians.data.totalPages} onPage={(p) => set('page', String(p))} />
        </>
      )}

      {adding && <AddClinicianDialog onClose={() => setAdding(false)} />}
    </>
  )
}

function AddClinicianDialog({ onClose }: { onClose: () => void }) {
  const brands = useBrands()
  const create = useCreateClinician()
  const once = useSubmitOnce()
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [email, setEmail] = useState('')
  const [npi, setNpi] = useState('')
  const [profession, setProfession] = useState('')
  const [brandId, setBrandId] = useState('')

  function submit(event: FormEvent) {
    event.preventDefault()
    once((done) =>
      create.mutate(
        {
        firstName: textOrNull(firstName),
        lastName: textOrNull(lastName),
        email: email.trim(),
        npi: textOrNull(npi),
        profession: textOrNull(profession),
        brandId: brandId || (brands.data?.items[0]?.brandId ?? ''),
      },
        { onSuccess: onClose, onSettled: done },
      ),
    )
  }

  return (
    <Dialog title="Add a clinician" onClose={onClose}>
      <p className="muted small">With a valid NPI the name and profession are filled in from NPPES.</p>
      <form onSubmit={submit} noValidate>
        <div className="form-grid">
          <Field label="NPI" error={fieldError(create.error, 'npi')}>
            {(props) => <input {...props} type="text" inputMode="numeric" maxLength={10} value={npi} onChange={(e) => setNpi(e.target.value)} />}
          </Field>
          <Field label="Profession" error={fieldError(create.error, 'profession')}>
            {(props) => <input {...props} type="text" maxLength={100} value={profession} onChange={(e) => setProfession(e.target.value)} />}
          </Field>
          <Field label="First name" error={fieldError(create.error, 'firstName')}>
            {(props) => <input {...props} type="text" maxLength={100} value={firstName} onChange={(e) => setFirstName(e.target.value)} />}
          </Field>
          <Field label="Last name" error={fieldError(create.error, 'lastName')}>
            {(props) => <input {...props} type="text" maxLength={100} value={lastName} onChange={(e) => setLastName(e.target.value)} />}
          </Field>
        </div>
        <Field label="Email" error={fieldError(create.error, 'email')}>
          {(props) => <input {...props} type="email" maxLength={254} value={email} onChange={(e) => setEmail(e.target.value)} required />}
        </Field>
        <Field label="Brand" error={fieldError(create.error, 'brandId')}>
          {(props) => (
            <select {...props} value={brandId} onChange={(e) => setBrandId(e.target.value)}>
              {(brands.data?.items ?? []).map((b) => (
                <option key={b.brandId} value={b.brandId}>
                  {b.name}
                </option>
              ))}
            </select>
          )}
        </Field>
        {create.error ? <ErrorNotice error={create.error} /> : null}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={create.isPending}>
            Cancel
          </button>
          <button type="submit" className="btn primary" disabled={create.isPending || !email.trim()}>
            {create.isPending ? 'Adding\u2026' : 'Add clinician'}
          </button>
        </div>
      </form>
    </Dialog>
  )
}
