import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router'
import { getDocuments } from '../services/api'
import StatusBadge from '../components/StatusBadge'
import UploadPanel from '../components/UploadPanel'

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' })

function DocumentsPage() {
  const [documents, setDocuments] = useState(null)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    getDocuments().then(setDocuments).catch((err) => setError(err.message))
  }, [])

  useEffect(load, [load])

  return (
    <>
      <h1 className="h3 mb-3">Documents</h1>
      <UploadPanel onChange={load} />
      {error && <div className="alert alert-danger">{error}</div>}
      {!documents && !error && <p>Loading...</p>}
      {documents?.length === 0 && <p>No documents yet.</p>}

      {documents?.length > 0 && (
        <div className="table-responsive">
          <table className="table align-middle">
            <thead>
              <tr>
                <th>File</th><th>Type</th><th>Vendor</th><th>Number</th><th className="text-end">Total</th>
                <th>Status</th><th>Uploaded by</th>
              </tr>
            </thead>
            <tbody>
              {documents.map((d) => (
                <tr key={d.id}>
                  <td>
                    <Link to={`/documents/${d.id}`}>{d.fileName}</Link>
                    {d.isPossibleDuplicate && (
                      <span className="badge text-bg-warning ms-2">Possible duplicate</span>
                    )}
                  </td>
                  <td>{d.documentType === 'CreditNote' ? 'Credit note' : 'Invoice'}</td>
                  <td>{d.vendorName}</td>
                  <td className="text-nowrap">{d.invoiceNumber}</td>
                  <td className="text-end text-nowrap">
                    {d.signedTotal === null ? '' : money.format(d.signedTotal)}
                  </td>
                  <td className="text-nowrap">
                    <StatusBadge status={d.submissionNumber === 0 ? 'Draft' : d.status} />
                    {d.currentApprovalStage !== 'None' && (
                      <span className="text-muted small ms-2">with {d.currentApprovalStage}</span>
                    )}
                  </td>
                  <td>{d.uploadedBy}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}

export default DocumentsPage