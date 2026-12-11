const APPROVERS = ['Admin', 'Reviewer', 'Manager', 'Finance']
const REPORTING = ['Admin', 'Manager', 'Finance']

// No "roles" means every signed-in user
export const NAV_ITEMS = [
  { path: '/', label: 'Dashboard' },
  { path: '/documents', label: 'Documents' },
  { path: '/approvals', label: 'Approvals', roles: APPROVERS },
  { path: '/reports', label: 'Reports', roles: REPORTING },
  { path: '/insights', label: 'AI Insights', roles: REPORTING },
  { path: '/notifications', label: 'Notifications' },
  { path: '/admin/users', label: 'Users', roles: ['Admin'] },
]