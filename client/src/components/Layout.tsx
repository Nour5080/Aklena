import { Link, NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function Layout() {
  const { role, logout } = useAuth()

  return (
    <>
      <header className="site-header">
        <div className="wrap site-header-row">
          <Link to="/" className="brand">أكلنا</Link>
          <nav aria-label="القائمة الرئيسية">
            {role === 'Admin' && (
              <>
                <NavLink to="/admin/dishes">الأطباق</NavLink>
                <NavLink to="/admin/import">استيراد</NavLink>
              </>
            )}
            {role === null ? (
              <NavLink to="/login">دخول</NavLink>
            ) : (
              <button type="button" className="link-button" onClick={logout}>خروج</button>
            )}
          </nav>
        </div>
      </header>
      <main className="wrap">
        <Outlet />
      </main>
    </>
  )
}
