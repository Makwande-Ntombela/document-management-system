import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../hooks/useAuth'
import { getDashboard } from '../services/api'

// A card with "to" can be clicked
function StatCard({ label, value, colour, to }) {
  const Box = to ? Link : 'div'

  return (
    <div className="col-sm-6 col-lg-4">
      <Box className="card stat" to={to}>
        <div className="stat-label">
          <span className={`stat-dot bg-${colour}`} />
          {label}
        </div>
        <div className="stat-value">{value}</div>
      </Box>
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
      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
        <h1 className="h3 mb-0">Welcome, {user.fullName}</h1>
        <Link className="btn btn-primary" to="/documents">Upload a document</Link>
      </div>
      {error && <div className="alert alert-danger">{error}</div>}
      {!summary && !error && <p>Loading...</p>}

      {summary && (
        <div className="row g-3">
          {!user.roles.includes('Viewer') && (
            <StatCard label="Waiting for your approval" to="/approvals"
              value={summary.awaitingMyApproval} colour="primary" />
          )}
          <StatCard label="Needs your correction" to="/documents"
            value={summary.needsMyCorrection} colour="danger" />
          <StatCard label="Drafts" to="/documents" value={summary.drafts} colour="secondary" />
          <StatCard label="Pending" value={summary.pending} colour="warning" />
          <StatCard label="Approved" value={summary.approved} colour="success" />
          <StatCard label="Rejected" value={summary.rejected} colour="danger" />
        </div>
      )}
    </>
  )
}

export default DashboardPage