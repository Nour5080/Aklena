import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './AuthContext'

/** Wraps the pages that need any logged-in user (cart, history, settings). */
export function RequireLogin() {
  const { role } = useAuth()
  const location = useLocation()

  if (role === null) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  return <Outlet />
}
