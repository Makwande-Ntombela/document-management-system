import { useEffect, useState } from 'react'
import { decideDocument, getApproval, overrideDocument, submitDocument } from '../services/api'
import StatusBadge from './StatusBadge'

const stageName = (stage) => (stage === 'Finance' ? 'Finance/Admin' : stage)

// "version" changes whenever the page reloads the document, which reloads this panel
function ApprovalPanel({ id, version, run, busy }) {
  const [state, setState] = useState(null)
  const [comment, setComment] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    getApproval(id).then(setState).catch((err) => setError(err.message))
  }, [id, version])

  if (!state) return error ? <div className="alert alert-danger">{error}</div> : null

  function decide(action, successMessage) {
    const body = {
      submissionNumber: state.submissionNumber,
      stage: state.currentStage,
      comment,
    }
    run(() => decideDocument(id, action, body), successMessage)
  }

  function override(decision) {
    if (!window.confirm('This skips the remaining approval stages. Continue?')) return

    const body = {
      submissionNumber: state.submissionNumber,
      stage: state.currentStage,
      decision,
      comment,
    }
    run(async () => {
      await overrideDocument(id, body)
      setComment('')
    }, `${decision} by Admin override.`)
  }

  return (
    <div className="card my-4">
      <div className="card-body">
        <h2 className="h5">Approval</h2>

        {state.currentStage !== 'None' && (
          <p>Waiting for: <strong>{stageName(state.currentStage)}</strong></p>
        )}
        {state.submitHint && <p className="text-muted">{state.submitHint}</p>}
        {state.decideHint && !state.canOverride && <p className="text-muted">{state.decideHint}</p>}

        {state.canSubmit && (
          <button className="btn btn-success mb-3" disabled={busy}
            onClick={() => run(() => submitDocument(id), 'Submitted for approval.')}>
            {state.submissionNumber === 0 ? 'Submit for approval' : 'Resubmit for approval'}
          </button>
        )}

        {state.canDecide && !state.canOverride && (
          <div className="mb-3">
            <textarea className="form-control mb-2" maxLength={1000}
              aria-label="Comment" placeholder="Comment (required to reject)"
              value={comment} onChange={(e) => setComment(e.target.value)} />
            <button className="btn btn-success me-2" disabled={busy}
              onClick={() => decide('approve', 'Approved.')}>
              Approve
            </button>
            <button className="btn btn-danger" disabled={busy || !comment.trim()}
              onClick={() => decide('reject', 'Rejected.')}>
              Reject
            </button>
          </div>
        )}

        {state.canOverride && (
          <div className="mb-3">
            <h3 className="h6 fw-bold">Admin override</h3>
            <p className="text-muted small">
              Finishes the document now, skipping the remaining stages. Your reason is recorded.
            </p>
            <textarea className="form-control mb-2" maxLength={900}
              aria-label="Reason for override" placeholder="Reason (required)"
              value={comment} onChange={(e) => setComment(e.target.value)} />
            <button className="btn btn-primary me-2" disabled={busy || !comment.trim()}
              onClick={() => override('Approved')}>
              Approve now
            </button>
            <button className="btn btn-danger" disabled={busy || !comment.trim()}
              onClick={() => override('Rejected')}>
              Reject now
            </button>
          </div>
        )}

        {state.history.length > 0 && (
          <div className="table-responsive">
            <table className="table table-sm mb-0">
              <thead>
                <tr><th>Round</th><th>Stage</th><th>Decision</th><th>By</th><th>When</th><th>Comment</th></tr>
              </thead>
              <tbody>
                {state.history.map((h) => (
                  <tr key={`${h.submissionNumber}-${h.stage}`}>
                    <td>{h.submissionNumber}</td>
                    <td>{stageName(h.stage)}</td>
                    <td><StatusBadge status={h.decision} /></td>
                    <td>{h.by}</td>
                    <td>{new Date(h.date).toLocaleString('en-ZA')}</td>
                    <td>{h.comment}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  )
}

export default ApprovalPanel