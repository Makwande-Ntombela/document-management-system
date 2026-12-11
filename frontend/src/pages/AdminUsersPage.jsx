import { useEffect, useState } from 'react'
import { useAuth } from '../hooks/useAuth'
import { changeRole, createUser, deleteUser, enableUser, getUsers } from '../services/api'

const ROLES = ['Admin', 'Reviewer', 'Manager', 'Finance', 'Viewer']
const EMPTY_FORM = { fullName: '', email: '', password: '', role: 'Viewer' }

function AdminUsersPage() {
  const { user: currentUser } = useAuth()
  const [users, setUsers] = useState([])
  const [form, setForm] = useState(EMPTY_FORM)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  useEffect(() => {
    getUsers().then(setUsers).catch((err) => setError(err.message))
  }, [])

  const update = (field) => (e) => setForm({ ...form, [field]: e.target.value })

  async function run(action, successMessage) {
    setError('')
    setMessage('')

    try {
      const result = await action()
      setUsers(await getUsers())
      setMessage(result?.message ?? successMessage)
      return true
    } catch (err) {
      setError(err.message)
      return false
    }
  }

  async function handleCreate(event) {
    event.preventDefault()
    if (await run(() => createUser(form), 'User created.')) setForm(EMPTY_FORM)
  }

  function handleDelete(u) {
    if (window.confirm(`Delete ${u.email}?`)) run(() => deleteUser(u.id), 'User deleted.')
  }

  return (
    <>
      <h1 className="h3 mb-3">Users</h1>
      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <form className="row g-2 mb-4 panel" onSubmit={handleCreate}>
        <div className="col-md-3">
          <input className="form-control" placeholder="Full name" required maxLength={150}
            value={form.fullName} onChange={update('fullName')} />
        </div>
        <div className="col-md-3">
          <input className="form-control" type="email" placeholder="Email" required
            value={form.email} onChange={update('email')} />
        </div>
        <div className="col-md-3">
          <input className="form-control" type="password" placeholder="Password" required
            minLength={6} autoComplete="new-password"
            value={form.password} onChange={update('password')} />
        </div>
        <div className="col-md-2">
          <select className="form-select" value={form.role} onChange={update('role')}>
            {ROLES.map((role) => <option key={role}>{role}</option>)}
          </select>
        </div>
        <div className="col-md-1 d-grid">
          <button className="btn btn-primary">Add</button>
        </div>
      </form>

      <div className="table-responsive">
        <table className="table align-middle">
          <thead>
            <tr><th>Name</th><th>Email</th><th>Role</th><th></th></tr>
          </thead>
          <tbody>
            {users.map((u) => (
              <tr key={u.id}>
                <td>
                  {u.fullName}
                  {u.isDisabled && <span className="badge text-bg-secondary ms-2">Disabled</span>}
                </td>
                <td>{u.email}</td>
                <td>
                  <select className="form-select form-select-sm"
                    value={u.roles[0] ?? ''}
                    disabled={u.id === currentUser.id}
                    onChange={(e) => run(() => changeRole(u.id, e.target.value), 'Role updated.')}>
                    {ROLES.map((role) => <option key={role}>{role}</option>)}
                  </select>
                </td>
                <td className="text-end">
                  {u.isDisabled ? (
                    <button className="btn btn-sm btn-outline-secondary"
                      onClick={() => run(() => enableUser(u.id), 'User enabled.')}>
                      Enable
                    </button>
                  ) : u.id !== currentUser.id && (
                    <button className="btn btn-sm btn-outline-danger" onClick={() => handleDelete(u)}>
                      Delete
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

export default AdminUsersPage