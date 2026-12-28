import { useRef, useState } from 'react'
import { ConfirmDialog, Empty, ErrorNotice } from '../ui'
import { SkeletonTable } from '../Skeleton'
import { ExtractionPanel } from './ExtractionPanel'
import { downloadDocument } from '../../lib/api'
import { formatDateTime, formatFileSize } from '../../lib/format'
import { useDeleteDocument, useDocuments, useUploadDocument } from '../../lib/queries'
import type { CredentialDocument } from '../../lib/types'

const ACCEPT = '.pdf,.png,.jpg,.jpeg,.webp'

/** Evidence files: a screenshot of a board page, a letter, a certificate. Bytes live on the server's disk, never in the page. */
export function DocumentsSection({ clinicianId, canUpload, canDelete }: { clinicianId: string; canUpload: boolean; canDelete: boolean }) {
  const documents = useDocuments(clinicianId)
  const upload = useUploadDocument()
  const remove = useDeleteDocument(clinicianId)
  const fileInput = useRef<HTMLInputElement>(null)
  const [deleting, setDeleting] = useState<CredentialDocument | null>(null)
  const [downloadError, setDownloadError] = useState<unknown>(null)
  const [reading, setReading] = useState<{ id: string; fileName: string } | null>(null)

  function onPick(files: FileList | null) {
    const file = files?.[0]
    if (!file) return
    upload.mutate(
      { clinicianId, file },
      {
        onSuccess: (doc) => setReading({ id: doc.credentialDocumentId, fileName: doc.fileName }),
        onSettled: () => {
          if (fileInput.current) fileInput.current.value = ''
        },
      },
    )
  }

  return (
    <section aria-labelledby="documents-heading">
      <div className="row between">
        <h2 id="documents-heading">Documents</h2>
        {canUpload && (
          <div>
            <button type="button" className="btn primary" disabled={upload.isPending} onClick={() => fileInput.current?.click()}>
              {upload.isPending ? 'Uploading\u2026' : 'Upload a file'}
            </button>
            <input
              ref={fileInput}
              className="visually-hidden"
              type="file"
              accept={ACCEPT}
              capture="environment"
              aria-label="Choose a file to upload"
              tabIndex={-1}
              disabled={upload.isPending}
              onChange={(e) => onPick(e.target.files)}
            />
          </div>
        )}
      </div>
      {canUpload && <p className="muted small">PDF or image. These are kept as evidence for verification results.</p>}
      {upload.error ? <ErrorNotice error={upload.error} /> : null}
      {downloadError ? <ErrorNotice error={downloadError} /> : null}

      {documents.isPending ? (
        <SkeletonTable
          rows={3}
          label="Loading documents"
          columns={[{ header: 'File' }, { header: 'Size', cell: 'mono' }, { header: 'Uploaded', cell: 'mono' }, { header: '', cell: 'actions-2' }]}
        />
      ) : documents.isError ? (
        <ErrorNotice error={documents.error} onRetry={() => documents.refetch()} />
      ) : documents.data.items.length === 0 ? (
        <Empty>No documents uploaded.</Empty>
      ) : (
        <div className="table-wrap">
          <table className="data">
            <thead>
              <tr>
                <th scope="col">File</th>
                <th scope="col">Size</th>
                <th scope="col">Uploaded</th>
                <th scope="col">
                  <span className="visually-hidden">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {documents.data.items.map((d) => (
                <tr key={d.credentialDocumentId}>
                  <td>{d.fileName}</td>
                  <td className="nowrap">{formatFileSize(d.sizeBytes)}</td>
                  <td className="nowrap">{formatDateTime(d.uploadedTimestamp)}</td>
                  <td className="actions">
                    <div className="row" style={{ justifyContent: 'flex-end' }}>
                      <button
                        type="button"
                        className="btn small"
                        onClick={() => {
                          setDownloadError(null)
                          downloadDocument(d.credentialDocumentId, d.fileName).catch(setDownloadError)
                        }}
                      >
                        Download
                      </button>
                      {canDelete && (
                        <button type="button" className="btn small danger" onClick={() => setDeleting(d)}>
                          Delete
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {reading && <ExtractionPanel credentialDocumentId={reading.id} fileName={reading.fileName} onClose={() => setReading(null)} />}

      {deleting && (
        <ConfirmDialog
          title="Delete this file?"
          consequence={`"${deleting.fileName}" is removed from storage. Any verification that cites it as evidence keeps its result but loses the file. This cannot be undone.`}
          confirmLabel="Delete file"
          busy={remove.isPending}
          error={remove.error}
          onClose={() => { remove.reset(); setDeleting(null) }}
          onConfirm={() => remove.mutate(deleting.credentialDocumentId, { onSuccess: () => setDeleting(null) })}
        />
      )}
    </section>
  )
}
