import { Link, Navigate, Route, Routes } from 'react-router-dom'
import { RequireAdmin } from './auth/RequireAdmin'
import { RequireLogin } from './auth/RequireLogin'
import { EmptyState } from './components/EmptyState'
import { Layout } from './components/Layout'
import { AdminLayout } from './pages/admin/AdminLayout'
import { DishList } from './pages/admin/DishList'
import { EditDish, NewDish } from './pages/admin/EditDish'
import { Import } from './pages/admin/Import'
import { Ingredients } from './pages/admin/Ingredients'
import { Methods } from './pages/admin/Methods'
import { Browse } from './pages/Browse'
import { Cart } from './pages/Cart'
import { DishDetails } from './pages/DishDetails'
import { Fridge } from './pages/Fridge'
import { History } from './pages/History'
import { Home } from './pages/Home'
import { Login } from './pages/Login'
import { NewParty } from './pages/NewParty'
import { PartyDishes } from './pages/PartyDishes'
import { PartyRoom } from './pages/PartyRoom'
import { Register } from './pages/Register'
import { Settings } from './pages/Settings'

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Home />} />
        <Route path="dishes" element={<Browse />} />
        <Route path="dishes/:id" element={<DishDetails />} />
        <Route path="fridge" element={<Fridge />} />
        <Route path="login" element={<Login />} />
        <Route path="register" element={<Register />} />
        <Route path="party/:code" element={<PartyRoom />} />
        <Route path="party/:code/dishes" element={<PartyDishes />}>
          <Route index element={<Browse />} />
          <Route path=":id" element={<DishDetails />} />
        </Route>
        <Route element={<RequireLogin />}>
          <Route path="cart" element={<Cart />} />
          <Route path="history" element={<History />} />
          <Route path="settings" element={<Settings />} />
          <Route path="party/new" element={<NewParty />} />
        </Route>
        <Route path="admin" element={<RequireAdmin />}>
          <Route element={<AdminLayout />}>
            <Route index element={<Navigate to="/admin/dishes" replace />} />
            <Route path="import" element={<Import />} />
            <Route path="ingredients" element={<Ingredients />} />
            <Route path="methods" element={<Methods />} />
            <Route path="dishes" element={<DishList />} />
            <Route path="dishes/new" element={<NewDish />} />
            <Route path="dishes/:id" element={<EditDish />} />
          </Route>
        </Route>
        <Route
          path="*"
          element={
            <EmptyState title="الصفحة دي مش موجودة">
              <p className="hint">يمكن اللينك اتغيّر.</p>
              <Link to="/dishes" className="button primary">ارجع للأطباق</Link>
            </EmptyState>
          }
        />
      </Route>
    </Routes>
  )
}
