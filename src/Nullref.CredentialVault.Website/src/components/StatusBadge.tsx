import { CREDENTIAL_STATUS, type StatusDisplay } from '../lib/status'
import type { CredentialStatus } from '../lib/types'

/**
 * The one place a status becomes text and colour (standard section 26). The glyph and the label carry the meaning; the
 * colour only reinforces it. Pass a `StatusDisplay` from `lib/status.ts` for non-credential statuses.
 */
export function StatusBadge({ display }: { display: StatusDisplay }) {
  return (
    <span className={`badge tone-${display.tone}`}>
      <span className="glyph" aria-hidden="true">
        {display.glyph}
      </span>
      {display.label}
    </span>
  )
}

export function CredentialStatusBadge({ status }: { status: CredentialStatus }) {
  return <StatusBadge display={CREDENTIAL_STATUS[status] ?? { label: status, tone: 'neutral', glyph: '?' }} />
}
