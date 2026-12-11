import { Navigate, Route, Routes } from 'react-router'
import Layout from './components/Layout'
import ProtectedRoute from './components/ProtectedRoute'
import { NAV_ITEMS } from './navigation'
import AdminUsersPage from './pages/AdminUsersPage'
import ComingSoonPage from './pages/ComingSoonPage'
import DashboardPage from './pages/DashboardPage'
import LoginPage from './pages/LoginPage'
import DocumentsPage from './pages/DocumentsPage'
import UploadPage from './pages/UploadPage'
import ReviewPage from './pages/ReviewPage'
import ApprovalsPage from './pages/ApprovalsPage'
import NotificationsPage from './pages/NotificationsPage'
import ReportsPage from './pages/ReportsPage'

const PAGES = {
  '/': <DashboardPage />,
  '/admin/users': <AdminUsersPage />,
  '/upload': <UploadPage />,
  '/documents': <DocumentsPage />, 
  '/approvals': <ApprovalsPage />,
  '/notifications': <NotificationsPage />,
  '/reports': <ReportsPage />,
}

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute />}>
        <Route element={<Layout />}>
          <Route path="/documents/:id" element={<ReviewPage />} />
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