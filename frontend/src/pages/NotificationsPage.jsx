import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { getNotifications, readAllNotifications } from '../services/api'

function NotificationsPage() {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    getNotifications().then(setData).catch((err) => setError(err.message))
  }, [])

  async function markAllRead() {
    try {
      await readAllNotifications()
      setData(await getNotifications())
      // Tells the menu to update its unread number
      window.dispatchEvent(new Event('notifications:changed'))
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <>
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h1 className="h3 mb-0">Notifications</h1>
        {data?.unread > 0 && (
          <button className="btn btn-sm btn-outline-secondary" onClick={markAllRead}>
            Mark all as read
          </button>
        )}
      </div>
      {error && <div className="alert alert-danger">{error}</div>}
      {!data && !error && <p>Loading...</p>}
      {data?.items.length === 0 && <p>No notifications yet.</p>}

      <div className="list-group">
        {data?.items.map((n) => (
          <Link key={n.id} to={`/documents/${n.documentId}`}
            className={`list-group-item list-group-item-action ${n.isRead ? '' : 'fw-bold'}`}>
            {n.message}
            <div className="small text-muted fw-normal">
              {new Date(n.createdAt).toLocaleString('en-ZA')}
            </div>
          </Link>
        ))}
      </div>
    </>
  )
}

export default NotificationsPage