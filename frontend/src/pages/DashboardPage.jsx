import { useEffect, useState } from 'react'
import { useAuth } from '../hooks/useAuth'
import { getDashboard } from '../services/api'

function StatCard({ label, value, colour }) {
  return (
    <div className="col-sm-6 col-lg-4">
      <div className={`card h-100 border-start border-4 border-${colour}`}>
        <div className="card-body">
          <div className="text-muted">{label}</div>
          <div className="display-6">{value}</div>
        </div>
      </div>
    </div>
  )
}

function DashboardPage() {
  const { user } = useAuth()
  const [summary, setSummary] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    getDashboard().then(setSummary).catch((err) => setError(err.message))
  }, [])

  return (
    <>
      <h1 className="h3 mb-4">Welcome, {user.fullName}</h1>
      {error && <div className="alert alert-danger">{error}</div>}
      {!summary && !error && <p>Loading...</p>}

      {summary && (
        <div className="row g-3">
          <StatCard label="Pending" value={summary.pending} colour="warning" />
          <StatCard label="Approved" value={summary.approved} colour="success" />
          <StatCard label="Rejected" value={summary.rejected} colour="danger" />
          {!user.roles.includes('Viewer') && (
            <StatCard label="Waiting for your approval"
              value={summary.awaitingMyApproval} colour="primary" />
          )}
          <StatCard label="Drafts" value={summary.drafts} colour="secondary" />
          <StatCard label="Needs your correction"
            value={summary.needsMyCorrection} colour="danger" />
        </div>
      )}
    </>
  )
}

export default DashboardPage