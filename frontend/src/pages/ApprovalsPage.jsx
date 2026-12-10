import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { getApprovalQueue } from '../services/api'

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' })

function ApprovalsPage() {
  const [documents, setDocuments] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    getApprovalQueue().then(setDocuments).catch((err) => setError(err.message))
  }, [])

  return (
    <>
      <h1 className="h3 mb-3">Waiting for your approval</h1>
      {error && <div className="alert alert-danger">{error}</div>}
      {!documents && !error && <p>Loading...</p>}
      {documents?.length === 0 && <p>Nothing is waiting for you.</p>}

      {documents?.length > 0 && (
        <div className="table-responsive">
          <table className="table align-middle">
            <thead>
              <tr>
                <th>File</th><th>Vendor</th><th>Number</th>
                <th className="text-end">Total</th><th>Uploaded by</th>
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
                  <td>{d.vendorName}</td>
                  <td>{d.invoiceNumber}</td>
                  <td className="text-end">{money.format(d.signedTotal)}</td>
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

export default ApprovalsPage