import { Link, Route, Routes } from 'react-router-dom'
import { RequireAdmin } from './auth/RequireAdmin'
import { RequireLogin } from './auth/RequireLogin'
import { Layout } from './components/Layout'
import { DishList } from './pages/admin/DishList'
import { EditDish, NewDish } from './pages/admin/EditDish'
import { Import } from './pages/admin/Import'
import { Ingredients } from './pages/admin/Ingredients'
import { Methods } from './pages/admin/Methods'
import { Browse } from './pages/Browse'
import { Cart } from './pages/Cart'
import { DishDetails } from './pages/DishDetails'
import { History } from './pages/History'
import { Login } from './pages/Login'
import { NewParty } from './pages/NewParty'
import { PartyRoom } from './pages/PartyRoom'
import { Register } from './pages/Register'
import { Settings } from './pages/Settings'

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Browse />} />
        <Route path="dishes/:id" element={<DishDetails />} />
        <Route path="login" element={<Login />} />
        <Route path="register" element={<Register />} />
        <Route path="party/:code" element={<PartyRoom />} />
        <Route element={<RequireLogin />}>
          <Route path="cart" element={<Cart />} />
          <Route path="history" element={<History />} />
          <Route path="settings" element={<Settings />} />
          <Route path="party/new" element={<NewParty />} />
        </Route>
        <Route path="admin" element={<RequireAdmin />}>
          <Route path="import" element={<Import />} />
          <Route path="ingredients" element={<Ingredients />} />
          <Route path="methods" element={<Methods />} />
          <Route path="dishes" element={<DishList />} />
          <Route path="dishes/new" element={<NewDish />} />
          <Route path="dishes/:id" element={<EditDish />} />
        </Route>
        <Route path="*" element={<p className="message">الصفحة دي مش موجودة. <Link to="/">ارجع للأطباق</Link></p>} />
      </Route>
    </Routes>
  )
}
