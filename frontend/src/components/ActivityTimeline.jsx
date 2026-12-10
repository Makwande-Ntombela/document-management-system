import { useEffect, useState } from 'react'
import { getAudit } from '../services/api'

function ActivityTimeline({ id, version }) {
  const [entries, setEntries] = useState([])
  const [error, setError] = useState('')

  useEffect(() => {
    getAudit(id).then(setEntries).catch((err) => setError(err.message))
  }, [id, version])

  return (
    <div className="mt-4">
      <h2 className="h5">Activity history</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      <ul className="list-group">
        {entries.map((e) => (
          <li key={e.id} className="list-group-item">
            <strong>{e.action}</strong> by {e.by}
            <div className="small text-muted">
              {new Date(e.createdAt).toLocaleString('en-ZA')}
              {e.details && ` | ${e.details}`}
            </div>
          </li>
        ))}
      </ul>
    </div>
  )
}

export default ActivityTimeline