import { useState } from 'react'
import { Link } from 'react-router-dom'
import { ErrorNotice } from '../ui'
import { SkeletonList } from '../Skeleton'
import { StatusBadge } from '../StatusBadge'
import { SignDialog } from './SignDialog'
import { ATTESTATION_STANDING, CHECKLIST_STATUS } from '../../lib/status'
import { formatDate, formatDateTime } from '../../lib/format'
import {
  useAttestations,
  useChecklists,
  useFcraDisclosure,
  useSignAttestation,
  useSignFcraDisclosure,
} from '../../lib/queries'
import type { ClinicianAttestation } from '../../lib/types'

/**
 * What a clinician has been asked to read, rate or sign: the background check disclosure, their skills checklists and the
 * attestations (HIPAA and the like). Signing here is the clinician's own act; staff cannot do it for them.
 */
export function MyAgreementsSection({
  clinicianId,
  clinicianName,
}: {
  clinicianId: string
  clinicianName: string
}) {
  const fcra = useFcraDisclosure(clinicianId)
  const checklists = useChecklists(clinicianId)
  const attestations = useAttestations(clinicianId)
  const signFcra = useSignFcraDisclosure(clinicianId)
  const signAttestation = useSignAttestation(clinicianId)
  const [signingFcra, setSigningFcra] = useState(false)
  const [signing, setSigning] = useState<ClinicianAttestation | null>(null)

  const open = (checklists.data?.items ?? []).filter((c) => c.status !== 'Cancelled')
  const outstanding = (attestations.data?.items ?? []).filter((a) => a.standing !== 'Signed').length

  return (
    <section aria-labelledby="agreements-heading">
      <h2 id="agreements-heading">Checklists and statements</h2>

      <h3>Skills checklists</h3>
      {checklists.isPending ? (
        <SkeletonList rows={1} label="Loading your checklists" />
      ) : checklists.isError ? (
        <ErrorNotice error={checklists.error} onRetry={() => checklists.refetch()} />
      ) : open.length === 0 ? (
        <p className="muted">Nothing to fill in right now.</p>
      ) : (
        <ul className="plain-list">
          {open.map((c) => (
            <li key={c.checklistAssignmentId}>
              <strong>{c.templateName}</strong> <StatusBadge display={CHECKLIST_STATUS[c.status]} />{' '}
              <span className="muted small">
                {c.answeredCount} of {c.itemCount} rated
              </span>{' '}
              <Link to={`/me/checklists/${c.checklistAssignmentId}`}>
                {c.status === 'Sent' ? 'Start' : c.status === 'InProgress' ? 'Continue' : 'View'}
              </Link>
            </li>
          ))}
        </ul>
      )}

      <h3>Background check disclosure</h3>
      {fcra.isPending ? (
        <SkeletonList rows={1} label="Loading" />
      ) : fcra.isError ? (
        <ErrorNotice error={fcra.error} onRetry={() => fcra.refetch()} />
      ) : fcra.data?.signature ? (
        <p>Signed on {formatDateTime(fcra.data.signature.signedTimestamp)}. Thank you.</p>
      ) : (
        <p>
          Before your agency can order a background check, you need to read and sign the disclosure
          and authorization.{' '}
          <button type="button" className="btn" onClick={() => setSigningFcra(true)}>
            Read and sign
          </button>
        </p>
      )}

      <h3>
        Statements to sign{' '}
        {outstanding > 0 && <span className="muted small">({outstanding} to do)</span>}
      </h3>
      {attestations.isPending ? (
        <SkeletonList rows={2} label="Loading statements" />
      ) : attestations.isError ? (
        <ErrorNotice error={attestations.error} onRetry={() => attestations.refetch()} />
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Statements to sign</caption>
            <thead>
              <tr>
                <th scope="col">Statement</th>
                <th scope="col">Status</th>
                <th scope="col">Valid until</th>
                <th scope="col">
                  <span className="sr-only">Action</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {(attestations.data?.items ?? []).map((a) => (
                <tr key={a.attestationTemplateId}>
                  <td>{a.name}</td>
                  <td>
                    <StatusBadge display={ATTESTATION_STANDING[a.standing]} />
                  </td>
                  <td>
                    {a.expiryDate
                      ? formatDate(a.expiryDate)
                      : a.standing === 'Signed'
                        ? 'No expiry'
                        : '—'}
                  </td>
                  <td>
                    {a.standing !== 'Signed' && (
                      <button type="button" className="btn small" onClick={() => setSigning(a)}>
                        Read and sign
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {signingFcra && fcra.data && (
        <SignDialog
          title={fcra.data.title}
          consentText={fcra.data.consentText}
          initialName={clinicianName}
          busy={signFcra.isPending}
          error={signFcra.error}
          onClose={() => setSigningFcra(false)}
          onSign={(value) => signFcra.mutate(value, { onSuccess: () => setSigningFcra(false) })}
        >
          <div className="statement" tabIndex={0} aria-label="Disclosure text">
            {fcra.data.text}
          </div>
        </SignDialog>
      )}

      {signing && (
        <SignDialog
          title={signing.name}
          consentText="I have read this statement and I agree to it. I agree to sign electronically by typing my name."
          initialName={clinicianName}
          busy={signAttestation.isPending}
          error={signAttestation.error}
          onClose={() => setSigning(null)}
          onSign={(value) =>
            signAttestation.mutate(
              { attestationTemplateId: signing.attestationTemplateId, model: value },
              { onSuccess: () => setSigning(null) },
            )
          }
        >
          <div className="statement" tabIndex={0} aria-label="Statement text">
            {signing.body}
          </div>
        </SignDialog>
      )}
    </section>
  )
}
