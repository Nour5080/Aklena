import { Link, Route, Routes } from 'react-router-dom'
import { Layout } from './components/Layout'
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
        <Route path="*" element={<p className="message">الصفحة دي مش موجودة. <Link to="/">ارجع للأطباق</Link></p>} />
      </Route>
    </Routes>
  )
}
