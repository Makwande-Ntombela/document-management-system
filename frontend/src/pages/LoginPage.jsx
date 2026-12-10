import { useState } from 'react'
import { Navigate } from 'react-router'
import { useAuth } from '../hooks/useAuth'

function LoginPage() {
  const { user, login } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  if (user) return <Navigate to="/" replace />

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setBusy(true)

    try {
      await login(email, password)
    } catch (err) {
      setError(err.message)
      setBusy(false)
    }
  }

  return (
    <main className="container py-5" style={{ maxWidth: 420 }}>
      <h1 className="h3 mb-4 text-center">Document Management</h1>

      <form className="card card-body shadow-sm" onSubmit={handleSubmit}>
        {error && <div className="alert alert-danger">{error}</div>}

        <label className="form-label" htmlFor="email">Email</label>
        <input id="email" type="email" className="form-control mb-3" required
          autoComplete="username"
          value={email} onChange={(e) => setEmail(e.target.value)} />

        <label className="form-label" htmlFor="password">Password</label>
        <input id="password" type="password" className="form-control mb-4" required
          autoComplete="current-password"
          value={password} onChange={(e) => setPassword(e.target.value)} />

        <button className="btn btn-primary" disabled={busy}>
          {busy ? 'Signing in...' : 'Sign in'}
        </button>
      </form>
    </main>
  )
}

export default LoginPage