import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { useAuth } from '../hooks/useAuth'
import { NAV_ITEMS } from '../navigation'
import { getNotifications } from '../services/api'

function Layout() {
  const { user, logout } = useAuth()
  const [open, setOpen] = useState(false)
  const [unread, setUnread] = useState(0)
  const { pathname } = useLocation()

  // Refresh the unread number on every page change and every 30 seconds
  useEffect(() => {
    const load = () => getNotifications().then((n) => setUnread(n.unread)).catch(() => {})

    load()
    const timer = setInterval(load, 30000)
    window.addEventListener('notifications:changed', load)

    return () => {
      clearInterval(timer)
      window.removeEventListener('notifications:changed', load)
    }
  }, [pathname])

  const items = NAV_ITEMS.filter(
    (item) => !item.roles || item.roles.some((role) => user.roles.includes(role)),
  )

  return (
    <>
         <nav className="navbar navbar-expand-xl app-nav">
        <div className="container">
            <Link className="navbar-brand" to="/">
            <span className="brand-mark" />
            Countersign
          </Link>
          <button className="navbar-toggler" type="button" aria-label="Toggle menu"
            onClick={() => setOpen(!open)}>
            <span className="navbar-toggler-icon" />
          </button>

          <div className={`collapse navbar-collapse ${open ? 'show' : ''}`}>
            <ul className="navbar-nav me-auto ms-xl-2 gap-1">
              {items.map((item) => (
                <li className="nav-item" key={item.path}>
                  <NavLink className="nav-link" to={item.path} end
                    onClick={() => setOpen(false)}>
                    {item.label}
                    {item.path === '/notifications' && unread > 0 && (
                      <span className="badge bg-danger ms-1">{unread}</span>
                    )}
                  </NavLink>
                </li>
              ))}
            </ul>
                        <div className="d-flex align-items-center gap-3 mt-2 mt-xl-0 ms-xl-2">
              <span className="text-muted small">{user.roles.join(', ')}</span>
              <button className="btn btn-outline-secondary btn-sm" onClick={logout}>
                Log out
              </button>
            </div>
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