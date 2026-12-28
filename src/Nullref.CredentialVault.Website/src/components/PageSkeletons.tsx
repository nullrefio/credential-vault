import { Seal } from './Seal'
import {
  Skeleton,
  SkeletonField,
  SkeletonRegion,
  SkeletonTable,
  type SkeletonColumn,
} from './Skeleton'

/** The title block of a page (`PageHead`) while the page itself is still arriving. */
export function PageHeadSkeleton() {
  return (
    <div className="page-head">
      <div>
        <Skeleton className="sk-title" w="14rem" />
        <Skeleton className="sk-sub" w="min(26rem, 90%)" />
      </div>
    </div>
  )
}

const GENERIC_COLUMNS: SkeletonColumn[] = [{}, {}, {}, { cell: 'badge' }]

/** A staff or clinician page, before its code has loaded: a title and a table-shaped body. */
export function PageSkeleton({ label = 'Loading' }: { label?: string }) {
  return (
    <SkeletonRegion label={label}>
      <PageHeadSkeleton />
      <SkeletonTable columns={GENERIC_COLUMNS} rows={6} />
    </SkeletonRegion>
  )
}

/** The pages that sit on a bare background (password reset, a reference form): one card with a title and a few fields. */
export function FormCardSkeleton({
  label = 'Loading',
  width = 440,
  fields = 2,
}: {
  label?: string
  width?: number
  fields?: number
}) {
  return (
    <SkeletonRegion label={label}>
      <div className="centered card" style={{ maxWidth: width }}>
        <Skeleton className="sk-title" w="70%" />
        <div className="sk-cell">
          <Skeleton w="92%" />
        </div>
        <div className="sk-cell">
          <Skeleton w="64%" />
        </div>
        <div style={{ marginTop: '1.25rem' }}>
          {Array.from({ length: fields }, (_, i) => (
            <SkeletonField
              key={i}
              label={i % 2 ? '6rem' : '8rem'}
              tall={fields > 3 && i === fields - 1}
            />
          ))}
        </div>
        <Skeleton button w="8rem" h="2.4rem" />
      </div>
    </SkeletonRegion>
  )
}

const CREDENTIAL_COLUMNS: SkeletonColumn[] = [
  { header: 'Credential', cell: 'text' },
  { header: 'Issued by' },
  { header: 'Number', cell: 'mono' },
  { header: 'Expires', cell: 'date' },
  { header: 'Status', cell: 'badge' },
  { header: '', cell: 'actions-2' },
]

/**
 * A clinician's record before the clinician has loaded: back link, avatar and name, the real tab names, and the first tab's
 * table. `tabs` are the labels this seat can see, so the tab row is already right when the data lands.
 */
export function ClinicianPageSkeleton({ tabs }: { tabs: string[] }) {
  return (
    <SkeletonRegion label="Loading the clinician">
      <p className="small">
        <Skeleton inline w="5.5rem" small />
      </p>
      <div className="person">
        <Skeleton circle w={56} h={56} />
        <div style={{ flex: 1 }}>
          <Skeleton className="sk-title" w="min(16rem, 70%)" />
          <div className="facts">
            <Skeleton inline w="6rem" small />
            <Skeleton inline w="8rem" small />
            <Skeleton inline w="5rem" small />
            <Skeleton inline w="11rem" small />
          </div>
        </div>
      </div>
      <div className="sk-tabs">
        {tabs.map((t) => (
          <span key={t}>{t}</span>
        ))}
      </div>
      <div className="row between" style={{ marginBottom: '0.6rem' }}>
        <h2>{tabs[0] ?? 'Credentials'}</h2>
      </div>
      <SkeletonTable columns={CREDENTIAL_COLUMNS} rows={4} />
    </SkeletonRegion>
  )
}

/** The letterhead and credentials table of a shared packet, while the link is being opened. */
export function PacketPageSkeleton() {
  return (
    <SkeletonRegion label="Opening the credential packet">
      <div className="stack packet-wrap">
        <div className="card">
          <div className="letterhead">
            <Skeleton circle w={64} h={64} />
            <div style={{ flex: 1 }}>
              <Skeleton className="sk-title" w="min(20rem, 80%)" />
              <Skeleton w="min(15rem, 60%)" />
              <Skeleton round h="1.9rem" w="13rem" className="sk-sub" />
            </div>
          </div>
          <div className="sk-kv">
            {[0, 1, 2, 3].map((i) => (
              <div key={i} style={{ display: 'contents' }}>
                <Skeleton small w="5.5rem" />
                <Skeleton small w={i % 2 ? '10rem' : '14rem'} />
              </div>
            ))}
          </div>
        </div>
        <section>
          <h2 style={{ marginBottom: '0.6rem' }}>Credentials</h2>
          <SkeletonTable
            rows={3}
            columns={[
              { header: 'Credential' },
              { header: 'Issued by' },
              { header: 'Number', cell: 'mono' },
              { header: 'Expires', cell: 'date' },
              { header: 'Status', cell: 'badge' },
              { header: 'Last verified', cell: 'two-line' },
            ]}
          />
        </section>
      </div>
    </SkeletonRegion>
  )
}

/** Before the first page has arrived there is nothing to copy the layout from, so the seal alone, softly pulsing. */
export function BootSplash() {
  return (
    <div className="sk-boot" role="status" aria-live="polite" aria-busy="true">
      <span className="visually-hidden">Loading</span>
      <Seal size={56} className="sk-boot-seal" />
    </div>
  )
}
