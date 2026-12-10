import { Navigate, Outlet } from 'react-router'
import { useAuth } from '../hooks/useAuth'

function ProtectedRoute({ roles }) {
  const { user, loading } = useAuth()

  if (loading) return <div className="container py-5">Loading...</div>
  if (!user) return <Navigate to="/login" replace />

  if (roles && !roles.some((role) => user.roles.includes(role))) {
    return (
      <div className="container py-5">
        <div className="alert alert-warning">You do not have access to this page.</div>
      </div>
    )
  }

  return <Outlet />
}

export default ProtectedRoute