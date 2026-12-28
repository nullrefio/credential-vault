import { useState } from 'react'
import { ConfirmDialog, Dialog, Empty, ErrorNotice, Field, fieldError } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { StatusBadge } from '../StatusBadge'
import { formatDateTime } from '../../lib/format'
import { useIssuePartnerKey, usePartnerKeys, useRevokePartnerKey } from '../../lib/queries'
import type { PartnerKey } from '../../lib/types'

const SNIPPET = `// Server side, with the Credential Vault .NET client
var vault = new CredentialVaultClient(baseUrl, httpClient);
vault.UseApiKey(Environment.GetEnvironmentVariable("CREDENTIALVAULT_PARTNER_KEY"));
var badge = await vault.Standing.GetBadgeSvgAsync(npi);   // null: show nothing
// Inline "badge" in the profile page. Cache it for 15 minutes.

// Or with curl:
// curl -H "X-Api-Key: $CREDENTIALVAULT_PARTNER_KEY" "<this site>/api/v1/standing/npi/<NPI>/badge.svg"`

/** Keys other systems use, and the badge snippet. Issuing and revoking need IntegrationManage; the key is shown once. */
export function PartnerKeysSection({ canManage }: { canManage: boolean }) {
  const keys = usePartnerKeys()
  const issue = useIssuePartnerKey()
  const revoke = useRevokePartnerKey()
  const [issuing, setIssuing] = useState(false)
  const [name, setName] = useState('')
  const [shown, setShown] = useState<string | null>(null)
  const [revoking, setRevoking] = useState<PartnerKey | null>(null)

  return (
    <section aria-labelledby="keys-heading">
      <div className="integration-head">
        <h2 id="keys-heading">Partner API keys</h2>
        {canManage && (
          <button type="button" className="btn primary" onClick={() => { setName(''); issue.reset(); setIssuing(true) }}>
            Issue a key
          </button>
        )}
      </div>
      <p className="muted small">A key lets another system ask where a clinician stands and fetch the &ldquo;Verified by Credential Vault&rdquo; badge. Only the first characters are kept here; the key is shown once, when it is issued.</p>
      {keys.isPending ? (
        <SkeletonTable rows={2} label="Loading keys" columns={[{ header: 'Name' }, { header: 'Key starts with' }, { header: 'Last used' }, { header: 'Status', cell: 'badge' }, { header: '', cell: 'actions' }]} />
      ) : keys.isError ? (
        <ErrorNotice error={keys.error} onRetry={() => keys.refetch()} />
      ) : (keys.data?.items ?? []).length === 0 ? (
        <Empty>No keys yet.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <caption className="sr-only">Partner API keys</caption>
            <thead>
              <tr>
                <th scope="col">Name</th>
                <th scope="col">Key starts with</th>
                <th scope="col">Last used</th>
                <th scope="col">Status</th>
                <th scope="col"><span className="sr-only">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              {(keys.data?.items ?? []).map((k) => (
                <tr key={k.partnerApiKeyId}>
                  <td>{k.name}</td>
                  <td className="mono">{k.keyPrefix}&hellip;</td>
                  <td>{k.lastUsedTimestamp ? formatDateTime(k.lastUsedTimestamp) : 'Never'}</td>
                  <td>
                    <StatusBadge display={k.revokedTimestamp ? { label: 'Revoked', tone: 'neutral', glyph: '–' } : { label: 'Active', tone: 'good', glyph: '✓' }} />
                  </td>
                  <td>
                    {canManage && !k.revokedTimestamp && (
                      <button type="button" className="btn small" aria-label={`Revoke the key for ${k.name}`} onClick={() => setRevoking(k)}>
                        Revoke
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <h3>Badge snippet</h3>
      <pre className="snippet" tabIndex={0} aria-label="Badge snippet">{SNIPPET}</pre>

      {issuing && (
        <Dialog title={shown ? 'Copy the key now' : 'Issue a partner key'} onClose={() => { setIssuing(false); setShown(null) }}>
          {shown ? (
            <>
              <p>This is the only time the key is shown. Put it in the other system&rsquo;s settings now.</p>
              <p><code className="key-once">{shown}</code></p>
              <div className="dialog-actions">
                <button type="button" className="btn primary" onClick={() => { setIssuing(false); setShown(null) }}>
                  I have copied it
                </button>
              </div>
            </>
          ) : (
            <form
              onSubmit={(e) => {
                e.preventDefault()
                issue.mutate(name, { onSuccess: (r) => setShown(r.key) })
              }}
            >
              <Field label="Who will hold this key?" hint="For example your job board" error={fieldError(issue.error, 'Name')}>
                {(props) => <input {...props} value={name} onChange={(e) => setName(e.target.value)} autoFocus />}
              </Field>
              {issue.isError && <ErrorNotice error={issue.error} />}
              <div className="dialog-actions">
                <button type="button" className="btn" onClick={() => setIssuing(false)}>Cancel</button>
                <button type="submit" className="btn primary" disabled={issue.isPending}>Issue key</button>
              </div>
            </form>
          )}
        </Dialog>
      )}

      {revoking && (
        <ConfirmDialog
          title="Revoke this key?"
          consequence={`The key for ${revoking.name} stops working at once. Anything using it will get a 401 until you issue it a new one.`}
          confirmLabel="Revoke key"
          busy={revoke.isPending}
          error={revoke.error}
          onConfirm={() => revoke.mutate(revoking.partnerApiKeyId, { onSuccess: () => setRevoking(null) })}
          onClose={() => setRevoking(null)}
        />
      )}
    </section>
  )
}
