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
                <NavLink to="/admin/ingredients">المكونات</NavLink>
                <NavLink to="/admin/methods">طرق التحضير</NavLink>
                <NavLink to="/admin/import">استيراد</NavLink>
              </>
            )}
            {role === null ? (
              <NavLink to="/login">دخول</NavLink>
            ) : (
              <>
                <NavLink to="/cart">السلة</NavLink>
                <NavLink to="/party/new">لمّة</NavLink>
                <NavLink to="/history">أكلت إيه</NavLink>
                <NavLink to="/settings">الإعدادات</NavLink>
                <button type="button" className="link-button" onClick={logout}>خروج</button>
              </>
            )}
          </nav>
        </div>
      </header>
      <main className="wrap">
        {/* key: logging in or out reloads the page's data, so the list switches between ranked and by name */}
        <Outlet key={role ?? 'visitor'} />
      </main>
    </>
  )
}
