import { NavLink, Outlet } from 'react-router-dom'

/** The admin pages share this row of tabs under the header. */
export function AdminLayout() {
  return (
    <>
      <nav className="admin-tabs" aria-label="إدارة الموقع">
        <NavLink to="/admin/dishes">الأطباق</NavLink>
        <NavLink to="/admin/ingredients">المكونات</NavLink>
        <NavLink to="/admin/methods">طرق التحضير</NavLink>
        <NavLink to="/admin/import">استيراد</NavLink>
      </nav>
      <Outlet />
    </>
  )
}
