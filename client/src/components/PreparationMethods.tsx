import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import type { PreparationMethod } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { methodStatusLabels } from '../labels'
import { ErrorMessage, Loading } from './Message'

/** Other people's ways to cook the dish, plus a form to share your own (logged in only). */
export function PreparationMethods({ dishId }: { dishId: string }) {
  const { role } = useAuth()
  const methods = useApi<PreparationMethod[]>(`/api/dishes/${dishId}/methods`)
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)
  const [writing, setWriting] = useState(false)

  async function remove(method: PreparationMethod) {
    if (!window.confirm('تمسح الطريقة دي؟')) return
    setBusy(true)
    setError(undefined)
    try {
      await api(`/api/methods/${method.id}`, { method: 'DELETE' })
      methods.reload()
    } catch (e) {
      setError(errorMessage(e, { 404: 'الطريقة دي مش موجودة.' }))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="methods">
      <h2>طرق تحضير تانية</h2>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {methods.loading && <Loading />}
      {methods.error !== undefined && <ErrorMessage onRetry={methods.reload}>{errorMessage(methods.error)}</ErrorMessage>}
      {methods.data?.length === 0 && <p className="hint">لسه محدش شارك طريقة تانية.</p>}
      {methods.data && methods.data.length > 0 && (
        <ul className="user-methods">
          {methods.data.map((m) => (
            <li key={m.id}>
              <h3 dir="auto">{m.title}</h3>
              <p className="hint">بقلم <bdi>{m.authorName}</bdi></p>
              {/* Plain text only: the steps are written by users. */}
              <p className="method-text" dir="auto">{m.instructions}</p>
              {m.isMine && (
                <div className="method-mine">
                  {m.status !== 'Published' && <span className="badge">{methodStatusLabels[m.status]}</span>}
                  <button type="button" disabled={busy} onClick={() => void remove(m)}>امسح</button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}

      {role === null ? (
        <p className="taste-login"><Link to="/login">سجّل دخول</Link> عشان تشارك طريقتك</p>
      ) : (
        writing
          ? <MethodForm dishId={dishId} onSent={methods.reload} />
          : <button type="button" onClick={() => setWriting(true)}>شارك طريقتك</button>
      )}
    </section>
  )
}

function MethodForm({ dishId, onSent }: { dishId: string; onSent: () => void }) {
  const [title, setTitle] = useState('')
  const [instructions, setInstructions] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [sent, setSent] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    setSent(false)
    try {
      await api(`/api/dishes/${dishId}/methods`, { method: 'POST', body: { title: title.trim(), instructions: instructions.trim() } })
      setTitle('')
      setInstructions('')
      setSent(true)
      onSent()
    } catch (e) {
      setError(errorMessage(e, {
        400: 'العنوان من 3 لـ 100 حرف، والخطوات من 20 لـ 4000 حرف. ولو عندك 3 طرق مستنية مراجعة، استنى لما تتراجع.',
      }))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="panel method-form" onSubmit={(e) => void submit(e)}>
      <h3>شارك طريقتك</h3>
      <label>
        العنوان
        <input value={title} minLength={3} maxLength={100} required dir="auto" onChange={(e) => setTitle(e.target.value)} />
      </label>
      <label>
        الخطوات
        <textarea
          value={instructions}
          minLength={20}
          maxLength={4000}
          required
          rows={8}
          dir="auto"
          onChange={(e) => setInstructions(e.target.value)}
        />
      </label>
      <p className="hint">{instructions.length}/4000</p>
      {error && <p className="taste-error" role="alert">{error}</p>}
      {sent && <p className="message message-ok" role="status">اتبعتت! هتظهر للناس بعد المراجعة.</p>}
      <button type="submit" className="primary" disabled={busy}>{busy ? 'بنبعت…' : 'ابعت'}</button>
    </form>
  )
}
