import { useLayoutEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigationType } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../cart/CartContext'
import { Dialog } from './Dialog'
import { Icon } from './Icon'

/** What the page lies on: a cotton sheet, a checked tablecloth, the dish page's blue, or nothing. */
function surfaceOf(path: string): 'cotton' | 'gingham' | 'cobalt' | 'plain' {
  // The dish pages inside a party look like the ones outside. Check them before the rest of /party/.
  if (/^\/party\/[^/]+\/dishes\/[^/]+/.test(path)) return 'cobalt'
  if (/^\/party\/[^/]+\/dishes\/?$/.test(path)) return 'plain'
  if (path === '/cart' || path.startsWith('/party/')) return 'gingham'
  if (path.startsWith('/dishes/')) return 'cobalt'
  if (path === '/dishes' || path === '/fridge' || path.startsWith('/admin')) return 'plain'
  return 'cotton'
}

export function Layout() {
  const { role, logout } = useAuth()
  const { ids } = useCart()
  const { pathname } = useLocation()
  const navigationType = useNavigationType()
  // A new page starts at its top. Back and Forward (POP) keep the place where the reader was.
  useLayoutEffect(() => {
    if (navigationType !== 'POP') window.scrollTo(0, 0)
  }, [pathname, navigationType])
  const [menuOpen, setMenuOpen] = useState(false)
  const surface = surfaceOf(pathname)
  const closeMenu = () => setMenuOpen(false)
  // The home and dish pages use the full width and place their own content.
  const full = pathname === '/' || surface === 'cobalt'

  const cartCount = ids.length > 0 && <span className="count">{ids.length}</span>

  return (
    <div className={`shell on-${surface}`}>
      <header className="site-header">
        <div className="wrap site-header-row">
          <Link to="/" className="brand">أكلنا</Link>

          {/* Wide screens: every page in one row. */}
          <nav className="nav-wide" aria-label="القائمة الرئيسية">
            <NavLink to="/dishes" end>كل الأطباق</NavLink>
            {role === null ? <NavLink to="/login">دخول</NavLink> : (
              <>
                <NavLink to="/cart">السلة {cartCount}</NavLink>
                <Link to="/party/new" className={pathname.startsWith('/party/') ? 'active' : undefined}>لمّة</Link>
                <NavLink to="/history">أكلت إيه</NavLink>
                <NavLink to="/settings">الإعدادات</NavLink>
                {role === 'Admin' && <NavLink to="/admin">الإدارة</NavLink>}
                <button type="button" className="bare" onClick={logout}>خروج</button>
              </>
            )}
          </nav>

          {/* Phones: the two most used pages, the rest behind the menu. */}
          <nav className="nav-narrow" aria-label="القائمة المختصرة">
            <Link to="/dishes" className="icon-button" aria-label="كل الأطباق"><Icon name="search" size={24} /></Link>
            {role === null ? <Link to="/login" className="nav-login">دخول</Link> : (
              <>
                <Link to="/cart" className="icon-button" aria-label={`السلة (${ids.length})`}>
                  <Icon name="cart" size={24} />{cartCount}
                </Link>
                <button type="button" className="bare icon-button" aria-label="القايمة" onClick={() => setMenuOpen(true)}>
                  <Icon name="menu" size={24} />
                </button>
              </>
            )}
          </nav>
        </div>
      </header>

      {menuOpen && role !== null && (
        <Dialog label="القايمة" className="menu" onClose={closeMenu}>
          <div className="menu-head">
            <Link to="/" className="brand" onClick={closeMenu}>أكلنا</Link>
            <button type="button" className="bare icon-button" aria-label="اقفل القايمة" onClick={closeMenu}>
              <Icon name="close" size={24} />
            </button>
          </div>
          {/* Any link closes the menu. */}
          <nav className="menu-links" aria-label="القايمة" onClick={closeMenu}>
            <Link to="/dishes">كل الأطباق</Link>
            <Link to="/fridge">عندي إيه في التلاجة؟</Link>
            <Link to="/cart">السلة</Link>
            <Link to="/party/new">لمّة</Link>
            <Link to="/history">أكلت إيه</Link>
            <Link to="/settings">الإعدادات</Link>
            {role === 'Admin' && <Link to="/admin">إدارة الموقع</Link>}
          </nav>
          <button type="button" className="on-blue" onClick={() => { closeMenu(); logout() }}>خروج</button>
        </Dialog>
      )}

      <main className={full ? undefined : 'wrap'}>
        {/* key: logging in or out reloads the page's data, so the list switches between ranked and by name */}
        <Outlet key={role ?? 'visitor'} />
      </main>
    </div>
  )
}
