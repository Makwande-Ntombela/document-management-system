import { useAuth } from '../hooks/useAuth'

function DashboardPage() {
  const { user } = useAuth()

  return (
    <>
      <h1 className="h3">Welcome, {user.fullName}</h1>
      <p className="text-muted">Signed in as {user.email}</p>
    </>
  )
}

export default DashboardPage