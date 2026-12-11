import { useState } from 'react'
import { useNavigate } from 'react-router'
import { uploadDocument } from '../services/api'

const MAX_BYTES = 10 * 1024 * 1024

function UploadPage() {
  const [documentType, setDocumentType] = useState('Invoice')
  const [file, setFile] = useState(null)
  const navigate = useNavigate()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')

    if (file.size > MAX_BYTES) {
      setError('The file is larger than 10 MB.')
      return
    }

    setBusy(true)
    try {
      const result = await uploadDocument(file, documentType)
      navigate(`/documents/${result.id}`)
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div style={{ maxWidth: 520 }}>
      <h1 className="h3 mb-3">Upload a document</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      <form className="card card-body" onSubmit={handleSubmit}>
        <label className="form-label" htmlFor="type">Document type</label>
        <select id="type" className="form-select mb-3"
          value={documentType} onChange={(e) => setDocumentType(e.target.value)}>
          <option value="Invoice">Invoice</option>
          <option value="CreditNote">Credit note</option>
        </select>

        <label className="form-label" htmlFor="file">File (PDF, JPG, PNG or TIFF, up to 10 MB)</label>
        <input id="file" type="file" className="form-control mb-3" required
          accept=".pdf,.jpg,.jpeg,.png,.tif,.tiff"
          onChange={(e) => setFile(e.target.files[0])} />

        <button className="btn btn-primary" disabled={busy}>
          {busy ? 'Uploading and reading...' : 'Upload'}
        </button>
      </form>
    </div>
  )
}

export default UploadPage