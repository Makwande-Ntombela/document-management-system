import { Link, Outlet } from 'react-router'
import { useAuth } from '../hooks/useAuth'

function Layout() {
  const { user, logout } = useAuth()

  return (
    <>
      <nav className="navbar navbar-dark bg-dark">
        <div className="container">
          <Link className="navbar-brand" to="/">Document Management</Link>
          {user.roles.includes('Admin') && (
            <Link className="nav-link text-white me-auto ms-3" to="/admin/users">Users</Link>
            )}
          <div className="d-flex align-items-center gap-3 text-white">
            <span>{user.fullName}</span>
            <span className="badge bg-info text-dark">{user.roles.join(', ')}</span>
            <button className="btn btn-outline-light btn-sm" onClick={logout}>
              Log out
            </button>
          </div>
        </div>
      </nav>
      <main className="container py-4">
        <Outlet />
      </main>
    </>
  )
}

export default Layout