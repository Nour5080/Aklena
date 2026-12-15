import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import tray from '../assets/tray.webp'
import { ErrorMessage } from '../components/Message'

export function NewParty() {
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function start() {
    setBusy(true)
    setError(undefined)
    try {
      // 200 means you already have an open party: the answer is the same, so we just go to it.
      const { code } = await api<{ code: string }>('/api/parties', { method: 'POST' })
      navigate(`/party/${code}`)
    } catch (e) {
      setError(errorMessage(e))
      setBusy(false)
    }
  }

  return (
    <div className="panel party-door">
      <img src={tray} alt="" width={220} height={220} />
      <h1>لمّة</h1>
      <p>
        ابدأ لمّة وابعت اللينك لصحابك. كل واحد يختار الأكلات اللي نفسه فيها،
        وإنت تقرر هتاكلوا إيه. اللي ملوش حساب يقدر يدخل باسمه بس.
      </p>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <button type="button" className="hot" disabled={busy} onClick={start}>
        {busy ? 'بنجهّز اللمّة…' : 'ابدأ لمّة'}
      </button>
    </div>
  )
}
