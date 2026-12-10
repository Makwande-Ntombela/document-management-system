import { useEffect, useState } from 'react'
import { getHealth } from './services/api'

function App() {
  const [health, setHealth] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    getHealth()
      .then(setHealth)
      .catch((err) => setError(err.message))
  }, [])

  return (
    <main className="container py-5">
      <h1 className="mb-4">Document Management System</h1>

      {!health && !error && (
        <div className="alert alert-info">Contacting the API...</div>
      )}

      {error && (
        <div className="alert alert-danger">Cannot reach the API: {error}</div>
      )}

      {health && (
        <div className="alert alert-success">
          API status: <strong>{health.status}</strong> ({health.framework})
        </div>
      )}
    </main>
  )
}

export default App