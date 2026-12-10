import { useEffect, useState } from 'react'
import { getDocumentFile, getDocuments } from '../services/api'

function DocumentsPage() {
  const [documents, setDocuments] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    getDocuments().then(setDocuments).catch((err) => setError(err.message))
  }, [])

  async function view(id) {
    const tab = window.open('', '_blank')

    try {
      const blob = await getDocumentFile(id)
      if (tab) tab.location = URL.createObjectURL(blob)
    } catch (err) {
      tab?.close()
      setError(err.message)
    }
  }

  return (
    <>
      <h1 className="h3 mb-3">Documents</h1>
      {error && <div className="alert alert-danger">{error}</div>}
      {!documents && !error && <p>Loading...</p>}
      {documents?.length === 0 && <p>No documents yet.</p>}

      {documents?.length > 0 && (
        <div className="table-responsive">
          <table className="table align-middle">
            <thead>
              <tr>
                <th>File</th><th>Type</th><th>Status</th>
                <th>Uploaded by</th><th>Uploaded</th><th></th>
              </tr>
            </thead>
            <tbody>
              {documents.map((d) => (
                <tr key={d.id}>
                  <td>{d.fileName}</td>
                  <td>{d.documentType === 'CreditNote' ? 'Credit note' : 'Invoice'}</td>
                  <td>{d.status}</td>
                  <td>{d.uploadedBy}</td>
                  <td>{new Date(d.uploadedAt).toLocaleString()}</td>
                  <td>
                    <button className="btn btn-sm btn-outline-primary" onClick={() => view(d.id)}>
                      View
                    </button>
                  </td>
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