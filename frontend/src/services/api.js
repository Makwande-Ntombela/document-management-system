const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5100'
const TOKEN_KEY = 'dms_token'

export const getToken = () => sessionStorage.getItem(TOKEN_KEY)
export const setToken = (token) => sessionStorage.setItem(TOKEN_KEY, token)
export const clearToken = () => sessionStorage.removeItem(TOKEN_KEY)

export async function apiFetch(path, options = {}) {
  const token = getToken()
  const headers = new Headers(options.headers)

  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (options.body && !(options.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json')
  }

  let response
  try {
    response = await fetch(`${API_URL}${path}`, { ...options, headers })
  } catch {
    throw new Error('Cannot reach the server. It may be waking up, so try again in a minute.')
  }

  if (response.status === 401 && token) {
    clearToken()
    window.dispatchEvent(new Event('auth:expired'))
  }

  const data = await response.json().catch(() => null)

  if (!response.ok) {
    throw new Error(data?.message ?? `Request failed (${response.status})`)
  }

  return data
}

export const login = (email, password) =>
  apiFetch('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify({ email, password }),
  })

export const getMe = () => apiFetch('/api/auth/me')

export const getUsers = () => apiFetch('/api/users')

export const createUser = (user) =>
  apiFetch('/api/users', { method: 'POST', body: JSON.stringify(user) })

export const changeRole = (id, role) =>
  apiFetch(`/api/users/${id}/role`, { method: 'PUT', body: JSON.stringify({ role }) })

export const getDashboard = () => apiFetch('/api/dashboard')

export const getDocuments = () => apiFetch('/api/documents')

export function uploadDocument(file, documentType) {
  const form = new FormData()
  form.append('file', file)
  form.append('documentType', documentType)

  return apiFetch('/api/documents', { method: 'POST', body: form })
}

export async function getDocumentFile(id) {
  const response = await fetch(`${API_URL}/api/documents/${id}/file`, {
    headers: { Authorization: `Bearer ${getToken()}` },
  })

  if (!response.ok) throw new Error('Could not open the file.')

  return response.blob()
}

export const getDocument = (id) => apiFetch(`/api/documents/${id}`)

export const saveDocument = (id, fields) =>
  apiFetch(`/api/documents/${id}`, { method: 'PUT', body: JSON.stringify(fields) })

export const retryExtraction = (id) =>
  apiFetch(`/api/documents/${id}/extract`, { method: 'POST' })

export const deleteDocument = (id) =>
  apiFetch(`/api/documents/${id}`, { method: 'DELETE' })

export const deleteUser = (id) => apiFetch(`/api/users/${id}`, { method: 'DELETE' })

export const enableUser = (id) => apiFetch(`/api/users/${id}/enable`, { method: 'POST' })

export const getApprovalQueue = () => apiFetch('/api/approvals')

export const getApproval = (id) => apiFetch(`/api/approvals/${id}`)

export const submitDocument = (id) =>
  apiFetch(`/api/approvals/${id}/submit`, { method: 'POST' })

// action is 'approve' or 'reject'
export const decideDocument = (id, action, body) =>
  apiFetch(`/api/approvals/${id}/${action}`, { method: 'POST', body: JSON.stringify(body) })

export const overrideDocument = (id, body) =>
  apiFetch(`/api/approvals/${id}/override`, { method: 'POST', body: JSON.stringify(body) })

export function replaceDocumentFile(id, file) {
  const form = new FormData()
  form.append('file', file)

  return apiFetch(`/api/documents/${id}/file`, { method: 'POST', body: form })
}

export const getNotifications = () => apiFetch('/api/notifications')

export const readAllNotifications = () =>
  apiFetch('/api/notifications/read-all', { method: 'POST' })

export const getAudit = (id) => apiFetch(`/api/audit/${id}`)

// Empty filters are left out of the address
const query = (filters) =>
  new URLSearchParams(Object.entries(filters).filter(([, value]) => value)).toString()

export const getReport = (filters) => apiFetch(`/api/reports?${query(filters)}`)

// format is 'pdf' or 'excel'
export async function getReportFile(format, filters) {
  const response = await fetch(`${API_URL}/api/reports/${format}?${query(filters)}`, {
    headers: { Authorization: `Bearer ${getToken()}` },
  })

  if (!response.ok) throw new Error('Could not create the export.')

  return response.blob()
}

export const getInsights = (filters) =>
  apiFetch(`/api/reports/insights?${query(filters)}`, { method: 'POST' })