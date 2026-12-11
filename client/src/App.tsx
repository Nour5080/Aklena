import { Link, Route, Routes } from 'react-router-dom'
import { RequireAdmin } from './auth/RequireAdmin'
import { Layout } from './components/Layout'
import { DishList } from './pages/admin/DishList'
import { EditDish, NewDish } from './pages/admin/EditDish'
import { Import } from './pages/admin/Import'
import { Browse } from './pages/Browse'
import { DishDetails } from './pages/DishDetails'
import { Login } from './pages/Login'
import { Register } from './pages/Register'

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Browse />} />
        <Route path="dishes/:id" element={<DishDetails />} />
        <Route path="login" element={<Login />} />
        <Route path="register" element={<Register />} />
        <Route path="admin" element={<RequireAdmin />}>
          <Route path="import" element={<Import />} />
          <Route path="dishes" element={<DishList />} />
          <Route path="dishes/new" element={<NewDish />} />
          <Route path="dishes/:id" element={<EditDish />} />
        </Route>
        <Route path="*" element={<p className="message">الصفحة دي مش موجودة. <Link to="/">ارجع للأطباق</Link></p>} />
      </Route>
    </Routes>
  )
}
