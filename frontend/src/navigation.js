const APPROVERS = ['Admin', 'Reviewer', 'Manager', 'Finance']

// No "roles" means every signed-in user
export const NAV_ITEMS = [
  { path: '/', label: 'Dashboard' },
  { path: '/upload', label: 'Upload' },
  { path: '/documents', label: 'Documents' },
  { path: '/approvals', label: 'Approvals', roles: APPROVERS },
  { path: '/reports', label: 'Reports', roles: ['Admin', 'Manager', 'Finance', 'Viewer'] },
  { path: '/notifications', label: 'Notifications' },
  { path: '/admin/users', label: 'Users', roles: ['Admin'] },
]