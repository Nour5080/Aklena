import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './AuthContext'

/** Wraps the admin routes. Outlet is where the matched page appears. */
export function RequireAdmin() {
  const { role } = useAuth()
  const location = useLocation()

  if (role === null) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (role !== 'Admin') return <Navigate to="/" replace />
  return <Outlet />
}
