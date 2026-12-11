import { useState } from 'react'
import { Link } from 'react-router'
import { getApproval, getDocument, submitDocument, uploadDocument } from '../services/api'

const MAX_BYTES = 10 * 1024 * 1024

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' })

// Uploads a file and shows what the AI read, without leaving the page
function UploadPanel({ onChange }) {
  const [documentType, setDocumentType] = useState('Invoice')
  const [file, setFile] = useState(null)
  const [inputKey, setInputKey] = useState(0)
  const [result, setResult] = useState(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function load(id) {
    const [details, approval] = await Promise.all([getDocument(id), getApproval(id)])
    setResult({ ...details, canSubmit: approval.canSubmit })
  }

  async function handleUpload(event) {
    event.preventDefault()
    setError('')
    setMessage('')
    setResult(null)

    if (file.size > MAX_BYTES) {
      setError('The file is larger than 10 MB.')
      return
    }

    setBusy(true)
    try {
      const { id } = await uploadDocument(file, documentType)
      setFile(null)
      setInputKey((key) => key + 1) // empties the file box
      onChange()
      await load(id)
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  async function handleSubmit() {
    setError('')
    setBusy(true)
    try {
      const { id } = result.document
      await submitDocument(id)
      setMessage('Submitted for approval.')
      onChange()
      await load(id)
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  const document = result?.document
  const failed = document?.processingStatus === 'ExtractionFailed'
  const ready = document?.processingStatus === 'Confirmed'

  return (
    <div className="card mb-4">
      <div className="card-body">
        <h2 className="h5">Upload a document</h2>

        <form className="row g-2 align-items-end" onSubmit={handleUpload}>
          <div className="col-md-3">
            <label className="form-label" htmlFor="type">Document type</label>
            <select id="type" className="form-select" value={documentType}
              onChange={(e) => setDocumentType(e.target.value)}>
              <option value="Invoice">Invoice</option>
              <option value="CreditNote">Credit note</option>
            </select>
          </div>
          <div className="col-md-6">
            <label className="form-label" htmlFor="file">PDF, JPG, PNG or TIFF, up to 10 MB</label>
            <input key={inputKey} id="file" type="file" className="form-control" required
              accept=".pdf,.jpg,.jpeg,.png,.tif,.tiff"
              onChange={(e) => setFile(e.target.files[0])} />
          </div>
          <div className="col-md-3">
            <button className="btn btn-primary w-100" disabled={busy}>
              {busy ? 'Working...' : 'Upload'}
            </button>
          </div>
        </form>

        {error && <div className="alert alert-danger mt-3 mb-0">{error}</div>}
        {message && <div className="alert alert-success mt-3 mb-0">{message}</div>}

        {document && (
          <div className="mt-3">
            <div className={`alert ${failed ? 'alert-warning' : 'alert-success'}`}>
              <strong>{failed ? 'Uploaded, but extraction failed.' : 'Extraction complete.'}</strong>
              {!failed && (
                <div>
                  {document.vendorName ?? 'Vendor not found'} | {document.invoiceNumber ?? 'No number'}
                  {' | '}{document.documentDate ?? 'No date'}
                  {document.signedTotal !== null && ` | ${money.format(document.signedTotal)}`}
                </div>
              )}
            </div>
            {result.warnings.map((w) => <div key={w} className="alert alert-warning">{w}</div>)}
            {result.duplicates.map((d, index) => (
              <div key={d.documentId ?? index} className="alert alert-danger">{d.message}</div>
            ))}
            <div className="d-flex gap-2">
              {ready && result.canSubmit && (
                <button className="btn btn-primary" onClick={handleSubmit} disabled={busy}>
                  Submit for approval
                </button>
              )}
              <Link className="btn btn-outline-secondary" to={`/documents/${document.id}`}>
                View document
              </Link>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}

export default UploadPanel
