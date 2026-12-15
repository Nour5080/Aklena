import { useState, type FormEvent } from 'react'
import { api, errorMessage } from '../api/client'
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
      <Devices />
    </>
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
