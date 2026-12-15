import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { AccountPage } from '../components/AccountPage'
import { ErrorMessage } from '../components/Message'

export function Login() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const from = useLocation().state?.from ?? '/'
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    try {
      await login(email, password)
      navigate(from, { replace: true })
    } catch (e) {
      setError(errorMessage(e, { 401: 'الإيميل أو الباسورد غلط. بعد 5 محاولات غلط الحساب بيقف 5 دقايق.' }))
      setBusy(false)
    }
  }

  return (
    <AccountPage>
      <form className="panel" onSubmit={submit}>
        <h1>تسجيل الدخول</h1>
        {error && <ErrorMessage>{error}</ErrorMessage>}
        <label>
          الإيميل
          <input type="email" dir="ltr" required autoComplete="email" maxLength={256}
            value={email} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label>
          الباسورد
          <input type="password" dir="ltr" required autoComplete="current-password" maxLength={128}
            value={password} onChange={(e) => setPassword(e.target.value)} />
        </label>
        <button type="submit" className="primary" disabled={busy}>{busy ? 'بندخّلك…' : 'دخول'}</button>
        <p>معندكش حساب؟ <Link to="/register">اعمل حساب</Link></p>
      </form>
    </AccountPage>
  )
}
