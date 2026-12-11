import { useState } from 'react'
import { getInsights } from '../services/api'

function AiInsights({ filters }) {
  const [text, setText] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function generate() {
    setBusy(true)
    setError('')
    try {
      setText((await getInsights(filters)).text)
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="card mb-4">
      <div className="card-body">
        <div className="d-flex justify-content-between align-items-center">
          <h2 className="h5 mb-0">AI insights</h2>
          <button className="btn btn-sm btn-primary" onClick={generate} disabled={busy}>
            {busy ? 'Thinking...' : 'Generate insights'}
          </button>
        </div>
        {error && <div className="alert alert-danger mt-3 mb-0">{error}</div>}
        {text && (
          <>
            <div className="mt-3" style={{ whiteSpace: 'pre-wrap' }}>{text}</div>
            <p className="small text-muted mt-2 mb-0">
              Written by AI from the figures below. Check them before acting.
            </p>
          </>
        )}
      </div>
    </div>
  )
}

export default AiInsights