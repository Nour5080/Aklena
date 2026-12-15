import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, errorMessage, hiddenNameMessage, isHiddenNameError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { AccountPage } from '../components/AccountPage'
import { ErrorMessage } from '../components/Message'

export function Register() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const [displayName, setDisplayName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    try {
      await api('/api/auth/register', { method: 'POST', body: { displayName, email, password } })
      await login(email, password)
      navigate('/', { replace: true })
    } catch (e) {
      setError(isHiddenNameError(e) ? hiddenNameMessage
        : errorMessage(e, { 409: 'الإيميل ده عليه حساب. سجّل دخولك بيه.' }))
      setBusy(false)
    }
  }

  return (
    <AccountPage>
      <form className="panel" onSubmit={submit}>
        <h1>حساب جديد</h1>
        {error && <ErrorMessage>{error}</ErrorMessage>}
        <label>
          اسمك
          <input required autoComplete="name" maxLength={100}
            value={displayName} onChange={(e) => setDisplayName(e.target.value)} />
        </label>
        <label>
          الإيميل
          <input type="email" dir="ltr" required autoComplete="email" maxLength={256}
            value={email} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label>
          الباسورد (8 حروف على الأقل)
          <input type="password" dir="ltr" required autoComplete="new-password" minLength={8} maxLength={128}
            value={password} onChange={(e) => setPassword(e.target.value)} />
        </label>
        <button type="submit" className="primary" disabled={busy}>{busy ? 'بنعمل الحساب…' : 'اعمل الحساب'}</button>
        <p>عندك حساب؟ <Link to="/login">سجّل دخولك</Link></p>
      </form>
    </AccountPage>
  )
}
