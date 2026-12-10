import { useState } from 'react'
import { Link } from 'react-router'
import { uploadDocument } from '../services/api'

const MAX_BYTES = 10 * 1024 * 1024

function UploadPage() {
  const [documentType, setDocumentType] = useState('Invoice')
  const [file, setFile] = useState(null)
  const [inputKey, setInputKey] = useState(0)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [busy, setBusy] = useState(false)

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setSuccess('')

    if (file.size > MAX_BYTES) {
      setError('The file is larger than 10 MB.')
      return
    }

    setBusy(true)
    try {
      await uploadDocument(file, documentType)
      setSuccess(`${file.name} was uploaded.`)
      setFile(null)
      setInputKey((key) => key + 1)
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
      {success && (
        <div className="alert alert-success">
          {success} <Link to="/documents">View documents</Link>
        </div>
      )}

      <form onSubmit={handleSubmit}>
        <label className="form-label" htmlFor="type">Document type</label>
        <select id="type" className="form-select mb-3"
          value={documentType} onChange={(e) => setDocumentType(e.target.value)}>
          <option value="Invoice">Invoice</option>
          <option value="CreditNote">Credit note</option>
        </select>

        <label className="form-label" htmlFor="file">File (PDF, JPG, PNG or TIFF, up to 10 MB)</label>
        <input key={inputKey} id="file" type="file" className="form-control mb-3" required
          accept=".pdf,.jpg,.jpeg,.png,.tif,.tiff"
          onChange={(e) => setFile(e.target.files[0])} />

        <button className="btn btn-primary" disabled={busy}>
          {busy ? 'Uploading...' : 'Upload'}
        </button>
      </form>
    </div>
  )
}

export default UploadPage