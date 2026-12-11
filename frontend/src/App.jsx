import { Navigate, Route, Routes } from 'react-router'
import Layout from './components/Layout'
import ProtectedRoute from './components/ProtectedRoute'
import { NAV_ITEMS } from './navigation'
import AdminUsersPage from './pages/AdminUsersPage'
import ComingSoonPage from './pages/ComingSoonPage'
import DashboardPage from './pages/DashboardPage'
import LoginPage from './pages/LoginPage'
import DocumentsPage from './pages/DocumentsPage'
import ReviewPage from './pages/ReviewPage'
import ApprovalsPage from './pages/ApprovalsPage'
import NotificationsPage from './pages/NotificationsPage'
import ReportsPage from './pages/ReportsPage'
import InsightsPage from './pages/InsightsPage'

const PAGES = {
  '/': <DashboardPage />,
  '/admin/users': <AdminUsersPage />,
  '/documents': <DocumentsPage />, 
  '/approvals': <ApprovalsPage />,
  '/notifications': <NotificationsPage />,
  '/reports': <ReportsPage />,
  '/insights': <InsightsPage />,
}

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute />}>
        <Route element={<Layout />}>
          <Route path="/documents/:id" element={<ReviewPage />} />
          <Route path="/upload" element={<Navigate to="/documents" replace />} />
          {NAV_ITEMS.map((item) => (
            <Route key={item.path} element={<ProtectedRoute roles={item.roles} />}>
              <Route path={item.path}
                element={PAGES[item.path] ?? <ComingSoonPage title={item.label} />} />
            </Route>
          ))}
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App