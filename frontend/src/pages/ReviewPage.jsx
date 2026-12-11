import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import ApprovalPanel from '../components/ApprovalPanel'
import {
  deleteDocument, getDocument, getDocumentFile, replaceDocumentFile,
  retryExtraction, saveDocument,
} from '../services/api'
import ActivityTimeline from '../components/ActivityTimeline'

const FIELDS = [
  ['vendorName', 'Vendor', 'text'],
  ['invoiceNumber', 'Document number', 'text'],
  ['documentDate', 'Document date', 'date'],
  ['subtotal', 'Subtotal (R)', 'number'],
  ['vatAmount', 'VAT (R)', 'number'],
  ['totalAmount', 'Total (R)', 'number'],
]

function toForm(document) {
  const form = { documentType: document.documentType }
  FIELDS.forEach(([name]) => { form[name] = document[name] ?? '' })
  return form
}

function ReviewPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const [data, setData] = useState(null)
  const [form, setForm] = useState(null)
  const [preview, setPreview] = useState('')
  const [fileVersion, setFileVersion] = useState(0)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)
  // The AI's details stay locked until the uploader chooses to correct them
  const [editing, setEditing] = useState(false)

  useEffect(() => {
    getDocument(id)
      .then((result) => {
        setData(result)
        setForm(toForm(result.document))
      })
      .catch((err) => setError(err.message))
  }, [id])

  // Loaded separately so that it refreshes after the file is replaced
  useEffect(() => {
    let url

    getDocumentFile(id)
      .then((blob) => {
        url = URL.createObjectURL(blob)
        setPreview(url)
      })
      .catch((err) => setError(err.message))

    return () => url && URL.revokeObjectURL(url)
  }, [id, fileVersion])

  async function run(action, successMessage) {
    setError('')
    setMessage('')
    setBusy(true)

    try {
      await action()
      const result = await getDocument(id)
      setData(result)
      setForm(toForm(result.document))
      setMessage(typeof successMessage === 'function' ? successMessage(result) : successMessage)
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  function handleSave(event) {
    event.preventDefault()
    run(async () => {
      await saveDocument(id, {
        ...form,
        subtotal: Number(form.subtotal),
        vatAmount: Number(form.vatAmount),
        totalAmount: Number(form.totalAmount),
      })
      setEditing(false)
    }, 'Details saved.')
  }

  function handleCancel() {
    setForm(toForm(data.document))
    setEditing(false)
  }

  function handleReplace(event) {
    const file = event.target.files[0]
    event.target.value = ''
    if (!file) return

    run(async () => {
      await replaceDocumentFile(id, file)
      setFileVersion((v) => v + 1)
      setEditing(false)
    }, (result) => (result.document.processingStatus === 'ExtractionFailed'
      ? 'File replaced.'
      : 'Extraction complete.'))
  }

  async function handleDelete() {
    if (!window.confirm('Delete this document? This cannot be undone.')) return

    setError('')
    setBusy(true)

    try {
      await deleteDocument(id)
      navigate('/documents')
    } catch (err) {
      setError(err.message)
      setBusy(false)
    }
  }

  if (!data) {
    return error ? <div className="alert alert-danger">{error}</div> : <p>Loading...</p>
  }

  const { document, canEdit, canDelete, warnings, duplicates } = data
  const update = (name) => (e) => setForm({ ...form, [name]: e.target.value })

  return (
    <>
      <Link to="/documents">Back to documents</Link>
      <h1 className="h4 my-3">{document.fileName}</h1>

      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}
      {warnings.map((w) => <div key={w} className="alert alert-warning">{w}</div>)}
      {duplicates.map((d, index) => (
        <div key={d.documentId ?? index} className="alert alert-danger">
          {d.message}{' '}
          {d.documentId && <Link to={`/documents/${d.documentId}`}>Open it</Link>}
        </div>
      ))}

      <ApprovalPanel id={id} version={data} run={run} busy={busy} />

      <div className="row g-4 panel">
        <div className="col-lg-7">
          {document.contentType === 'application/pdf' && preview && (
            <iframe title="Document" src={preview} className="w-100 border rounded-3 bg-white" style={{ height: 600 }} />
          )}
          {['image/png', 'image/jpeg'].includes(document.contentType) && preview && (
            <img src={preview} alt="Document" className="img-fluid border" />
          )}
          {document.contentType === 'image/tiff' && preview && (
            <a href={preview} download={document.fileName}>Download TIFF to view it</a>
          )}
        </div>

        <form className="col-lg-5" onSubmit={handleSave}>
          <fieldset disabled={!editing || busy}>
            <label className="form-label" htmlFor="documentType">Document type</label>
            <select id="documentType" className="form-select mb-3"
              value={form.documentType} onChange={update('documentType')}>
              <option value="Invoice">Invoice</option>
              <option value="CreditNote">Credit note</option>
            </select>

            {FIELDS.map(([name, label, type]) => (
              <div className="mb-3" key={name}>
                <label className="form-label" htmlFor={name}>{label}</label>
                <input id={name} type={type} className="form-control" required
                  step={type === 'number' ? '0.01' : undefined}
                  value={form[name]} onChange={update(name)} />
              </div>
            ))}

            {form.documentType === 'CreditNote' && (
              <div className="alert alert-info">
                Credit note amounts are deducted from report totals.
              </div>
            )}

          </fieldset>

          {/* The keys stop "Correct details" turning into a submit button mid-click */}
          {canEdit && !editing && (
            <div className="d-flex gap-2 mt-3">
              <button key="correct" type="button" className="btn btn-outline-secondary"
                disabled={busy} onClick={() => setEditing(true)}>
                Correct details
              </button>
              <button key="retry" type="button" className="btn btn-outline-secondary" disabled={busy}
                onClick={() => run(() => retryExtraction(id), 'Extraction complete.')}>
                Read again with AI
              </button>
            </div>
          )}
          {canEdit && editing && (
            <div className="d-flex gap-2 mt-3">
              <button key="save" className="btn btn-primary" disabled={busy}>Save details</button>
              <button key="cancel" type="button" className="btn btn-outline-secondary"
                disabled={busy} onClick={handleCancel}>
                Cancel
              </button>
            </div>
          )}

          {canEdit && (
            <div className="mt-3">
              <label className="form-label" htmlFor="replace">Replace the file</label>
              <input id="replace" type="file" className="form-control" disabled={busy}
                accept=".pdf,.jpg,.jpeg,.png,.tif,.tiff" onChange={handleReplace} />
            </div>
          )}

          {canDelete && (
            <button type="button" className="btn btn-outline-danger mt-3"
              disabled={busy} onClick={handleDelete}>
              Delete document
            </button>
          )}
        </form>
        
      </div>
            <ActivityTimeline id={id} version={data} />
    </>
  )
}

// A new key gives a fresh page when you jump from one document to another
function ReviewRoute() {
  const { id } = useParams()
  return <ReviewPage key={id} />
}

export default ReviewRoute