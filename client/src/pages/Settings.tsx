import { useState, type FormEvent } from 'react'
import { ApiError, api, errorMessage } from '../api/client'
import type { Settings as SettingsData } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { ErrorMessage, Loading } from '../components/Message'

const minDays = 1
const maxDays = 60 // D-45, same limits as the server

export function Settings() {
  const settings = useApi<SettingsData>('/api/me/settings')

  if (settings.loading) return <Loading />
  if (!settings.data) return <ErrorMessage onRetry={settings.reload}>{errorMessage(settings.error)}</ErrorMessage>

  // The form starts from the saved value; it is a separate component so its state begins with that value.
  return (
    <>
      <SettingsForm initial={settings.data.cooldownDays} />
      <PasswordForm />
      <Devices />
    </>
  )
}

/** The server's English detail says which 400 it is. */
function passwordError(error: unknown): string {
  if (error instanceof ApiError && error.status === 400) {
    if (error.message.includes('current password')) {
      return 'الباسورد الحالي غلط. بعد 5 محاولات غلط لازم تستنى 5 دقايق.'
    }
    if (error.message.includes('different')) return 'الباسورد الجديد لازم يكون غير الحالي.'
  }
  return errorMessage(error, { 409: 'حصل تغيير تاني في حسابك في نفس اللحظة. جرّب تاني.' })
}

function PasswordForm() {
  const { changePassword } = useAuth()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [again, setAgain] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [saved, setSaved] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setSaved(false)
    // A typing mistake would lock the owner out: there is no "forgot password" to fix it.
    if (next !== again) return setError('الباسورد الجديد مش زي بعضه في الخانتين.')
    setBusy(true)
    setError(undefined)
    try {
      await changePassword(current, next)
      setCurrent('')
      setNext('')
      setAgain('')
      setSaved(true)
    } catch (e) {
      setError(passwordError(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h2>الباسورد</h2>
      {saved && <p className="message message-ok" role="status">اتغيّر. أي جهاز تاني كان مفتوح خرج.</p>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <label>
        الباسورد الحالي
        <input type="password" dir="ltr" required autoComplete="current-password" maxLength={128}
          value={current} onChange={(e) => setCurrent(e.target.value)} />
      </label>
      <label>
        الباسورد الجديد (8 حروف على الأقل)
        <input type="password" dir="ltr" required autoComplete="new-password" minLength={8} maxLength={128}
          value={next} onChange={(e) => setNext(e.target.value)} />
      </label>
      <label>
        اكتب الجديد تاني
        <input type="password" dir="ltr" required autoComplete="new-password" maxLength={128}
          value={again} onChange={(e) => setAgain(e.target.value)} />
      </label>
      <p className="hint">لما تغيّره، أي جهاز تاني مفتوح بحسابك هيخرج. الجهاز ده هيفضل مفتوح.</p>
      <button type="submit" className="primary" disabled={busy}>{busy ? 'بنغيّره…' : 'غيّر الباسورد'}</button>
    </form>
  )
}

/** Cancels every token of this account on the server, so this device has to log in again too. */
function Devices() {
  const { logout } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function logoutEverywhere() {
    setBusy(true)
    setError(undefined)
    try {
      await api('/api/auth/logout-everywhere', { method: 'POST' })
      logout() // this page needs a login, so the login page opens by itself
    } catch (e) {
      setError(errorMessage(e))
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <h2>الأجهزة</h2>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <p className="hint">لو نسيت حسابك مفتوح على جهاز تاني، اخرج من كل الأجهزة. هتسجّل دخولك من جديد هنا كمان.</p>
      <button type="button" className="danger" disabled={busy} onClick={logoutEverywhere}>
        {busy ? 'بنخرّجك…' : 'اخرج من كل الأجهزة'}
      </button>
    </section>
  )
}

function SettingsForm({ initial }: { initial: number }) {
  const [days, setDays] = useState(String(initial))
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [saved, setSaved] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    setSaved(false)
    try {
      await api('/api/me/settings', { method: 'PUT', body: { cooldownDays: Number(days) } })
      setSaved(true)
    } catch (e) {
      setError(errorMessage(e, { 400: `اكتب رقم من ${minDays} لـ ${maxDays}.` }))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h1>الإعدادات</h1>
      {saved && <p className="message message-ok" role="status">اتحفظ.</p>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <label>
        الطبق اللي أكلته يرجع لأول القايمة بعد كام يوم؟
        <input type="number" inputMode="numeric" required min={minDays} max={maxDays} step={1}
          value={days} onChange={(e) => { setDays(e.target.value); setSaved(false) }} />
      </label>
      <p className="hint">من {minDays} لـ {maxDays} يوم. قبلها بيفضل الطبق نازل في الترتيب، وكل ما الأيام تعدّي بيطلع.</p>
      <button type="submit" className="primary" disabled={busy}>{busy ? 'بنحفظ…' : 'احفظ'}</button>
    </form>
  )
}
