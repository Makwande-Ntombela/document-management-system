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
    <main className="welcome">
      <section className="welcome-intro">
        <h1 className="welcome-name">Countersign</h1>
        <p className="welcome-lead">
          Upload an invoice or credit note. AI reads the details, and the right
          people sign it off.
        </p>
        <ol className="welcome-steps">
          <li>A reviewer checks the details</li>
          <li>A manager approves the spend</li>
          <li>Finance or Admin gives the final sign-off</li>
        </ol>
      </section>

      <section className="welcome-form">
        <form onSubmit={handleSubmit}>
          <h2 className="h4 fw-bold mb-4">Sign in to your account</h2>

          {error && <div className="alert alert-danger">{error}</div>}

          <label className="form-label" htmlFor="email">Email</label>
          <input id="email" type="email" className="form-control mb-3" required
            autoComplete="username"
            value={email} onChange={(e) => setEmail(e.target.value)} />

          <label className="form-label" htmlFor="password">Password</label>
          <input id="password" type="password" className="form-control mb-4" required
            autoComplete="current-password"
            value={password} onChange={(e) => setPassword(e.target.value)} />

          <button className="btn btn-primary w-100" disabled={busy}>
            {busy ? 'Signing in...' : 'Sign in'}
          </button>
        </form>
      </section>
    </main>
  )
}

export default LoginPage