import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError, api, errorMessage } from '../api/client'
import type { DishSummary, PagedResult, Party, PartyCartItem } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { getToken } from '../auth/session'
import { DishImage } from '../components/DishImage'
import { ErrorMessage, Loading } from '../components/Message'
import { forgetGuestToken, partyToken, usePartyHub } from '../party'
import { JoinParty } from './JoinParty'

type State = { key: string; party?: Party; error?: unknown }

export function PartyRoom() {
  const { code = '' } = useParams()
  const { role } = useAuth()
  const loggedIn = role !== null
  const token = partyToken(code, loggedIn ? getToken() : null)

  // `attempt` changes after joining; `version` changes to reload the same party (live update, after a write).
  const [attempt, setAttempt] = useState(0)
  const [version, setVersion] = useState(0)
  const [state, setState] = useState<State>({ key: '' })
  const key = `${code}|${token ?? ''}|${attempt}`
  const reload = () => setVersion((v) => v + 1)

  // Loads the party. An answer for an older key does not count (same idea as useApi).
  useEffect(() => {
    if (!token) return
    const controller = new AbortController()
    api<Party>(`/api/parties/${code}`, { token, signal: controller.signal })
      .then((party) => setState({ key, party }))
      .catch((error) => {
        if (controller.signal.aborted) return
        const status = error instanceof ApiError ? error.status : -1
        // A guest whose token the server rejects is not in this party (anymore).
        if (!loggedIn && (status === 401 || status === 404)) forgetGuestToken(code)
        // A failed reload keeps the room on screen, unless we were thrown out.
        const lost = status === 401 || status === 403 || status === 404
        setState((old) => (old.key === key && old.party && !lost ? old : { key, error }))
      })
    return () => controller.abort()
  }, [code, token, key, loggedIn, version])

  const current = state.key === key ? state : { key }
  usePartyHub(code, token, current.party !== undefined, reload)

  const status = current.error instanceof ApiError ? current.error.status : -1
  const needsJoin = !token || (loggedIn && status === 403)
  if (needsJoin) return <JoinParty code={code} onJoined={() => setAttempt((a) => a + 1)} />
  if (current.party) return <Room party={current.party} token={token} reload={reload} />
  if (current.error === undefined) return <Loading />
  if (loggedIn && status === 404) {
    return <p className="message">اللمّة دي مش موجودة. <Link to="/">ارجع للأطباق</Link></p>
  }
  return <ErrorMessage onRetry={reload}>{errorMessage(current.error, { 401: 'مش قادرين نتأكد إنك في اللمّة. سجّل دخولك تاني.' })}</ErrorMessage>
}

type RoomProps = { party: Party; token: string; reload: () => void }

function Room({ party, token, reload }: RoomProps) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [copied, setCopied] = useState(false)
  const open = party.status === 'Open'
  const link = `${window.location.origin}/party/${party.code}`
  const names = new Map(party.participants.map((p) => [p.id, p.name]))

  /** One write at a time. Whatever the answer, we reload so the screen matches the server. */
  async function run(request: () => Promise<void>, special: Record<number, string> = {}) {
    setBusy(true)
    setError(undefined)
    try {
      await request()
    } catch (e) {
      setError(errorMessage(e, { 401: 'مش قادرين نتأكد إنك في اللمّة. حدّث الصفحة.', ...special }))
    } finally {
      setBusy(false)
      reload()
    }
  }

  const write = (method: 'PUT' | 'DELETE', dishId: string, special: Record<number, string> = {}) =>
    run(async () => { await api(`/api/parties/${party.code}/cart/${dishId}`, { method, token }) }, {
      400: 'سلة اللمّة وصلت 30 طبق.',
      403: 'مش مسموح لك بده.',
      404: 'الطبق ده مش موجود.',
      409: 'اللمّة خلصت.',
      ...special,
    })

  const add = (dishId: string) => write('PUT', dishId)
  const removeMine = (dishId: string) => write('DELETE', dishId, { 404: 'اختيارك ده اتشال قبل كده.' })

  function decide(item: PartyCartItem) {
    if (!window.confirm(`متأكد؟ هيتسجّل إنكم أكلتوا ${item.nameAr}. مفيش تراجع.`)) return
    run(async () => {
      await api(`/api/parties/${party.code}/decide`, { method: 'POST', body: { dishId: item.dishId }, token })
    }, { 400: 'الطبق ده مش في سلة اللمّة.', 403: 'ده لصاحب اللمّة بس.', 409: 'اللمّة خلصت.' })
  }

  function end() {
    if (!window.confirm('متأكد إنك عايز تخلّص اللمّة؟')) return
    run(async () => {
      await api(`/api/parties/${party.code}/end`, { method: 'POST', token })
    }, { 403: 'ده لصاحب اللمّة بس.', 409: 'اللمّة خلصت.' })
  }

  async function copy() {
    try {
      await navigator.clipboard.writeText(link)
      setCopied(true)
      setTimeout(() => setCopied(false), 2000)
    } catch {
      setError('مقدرناش ننسخ اللينك. انسخه بإيدك من الخانة.')
    }
  }

  return (
    <>
      <h1>لمّة</h1>
      {error && <ErrorMessage>{error}</ErrorMessage>}

      {party.status === 'Decided' && party.decidedDish && (
        <div className="party-banner" role="status">
          <DishImage url={party.decidedDish.imageUrl} name={party.decidedDish.nameAr} />
          <h2>هناكل: {party.decidedDish.nameAr}</h2>
        </div>
      )}
      {party.status === 'Decided' && !party.decidedDish && <p className="party-banner" role="status">اللمّة اتحسمت.</p>}
      {party.status === 'Ended' && <p className="party-banner" role="status">اللمّة خلصت</p>}

      {open && (
        <div className="party-share">
          <input readOnly dir="ltr" aria-label="لينك اللمّة" value={link} onFocus={(e) => e.target.select()} />
          <button type="button" onClick={copy}>{copied ? 'اتنسخ' : 'انسخ اللينك'}</button>
        </div>
      )}

      <section className="party-section">
        <h2>اللي في اللمّة ({party.participants.length})</h2>
        <ul className="chips">
          {party.participants.map((p) => (
            <li key={p.id} className="chip">
              {p.name}
              {p.id === party.myParticipantId && ' (إنت)'}
              {p.isHost && <span className="badge">صاحب اللمّة</span>}
            </li>
          ))}
        </ul>
      </section>

      <section className="party-section">
        <h2>السلة</h2>
        {party.cart.length === 0 ? (
          <p className="hint">لسه محدش اختار حاجة.</p>
        ) : (
          <ul className="item-list">
            {party.cart.map((item) => (
              <li key={item.dishId}>
                <DishImage url={item.imageUrl} name={item.nameAr} />
                <div className="party-line">
                  <Link to={`/dishes/${item.dishId}`}>{item.nameAr}</Link>
                  <span className="item-meta-text">
                    {item.count} · {item.addedBy.map((id) => names.get(id) ?? '؟').join('، ')}
                  </span>
                </div>
                {open && (
                  <div className="item-actions">
                    {item.addedByMe ? (
                      <button type="button" disabled={busy} onClick={() => removeMine(item.dishId)}>شيل اختياري</button>
                    ) : (
                      <button type="button" disabled={busy} onClick={() => add(item.dishId)}>وأنا كمان</button>
                    )}
                    {party.isHost && (
                      <button type="button" className="primary" disabled={busy} onClick={() => decide(item)}>هناكل ده</button>
                    )}
                  </div>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>

      {open && <AddDish cart={party.cart} busy={busy} onAdd={add} />}

      {open && party.isHost && (
        <div className="actions">
          <button type="button" className="danger" disabled={busy} onClick={end}>خلّص اللمّة</button>
        </div>
      )}
    </>
  )
}

type Results = { text: string; items?: DishSummary[]; error?: string }

/** A search box for dishes. It waits 300 ms after typing stops before asking the server. */
function AddDish({ cart, busy, onAdd }: { cart: PartyCartItem[]; busy: boolean; onAdd: (dishId: string) => void }) {
  const [text, setText] = useState('')
  const [results, setResults] = useState<Results>()
  const search = text.trim()

  // Each keystroke restarts the timer and cancels the previous request.
  useEffect(() => {
    if (!search) return
    const controller = new AbortController()
    const timer = setTimeout(() => {
      api<PagedResult<DishSummary>>(`/api/dishes?search=${encodeURIComponent(search)}&pageSize=8`, { signal: controller.signal })
        .then((page) => setResults({ text: search, items: page.items }))
        .catch((e) => {
          if (!controller.signal.aborted) setResults({ text: search, error: errorMessage(e) })
        })
    }, 300)
    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [search])

  // Results of an older search do not show.
  const shown = search && results?.text === search ? results : undefined
  const mine = new Set(cart.filter((i) => i.addedByMe).map((i) => i.dishId))

  return (
    <section className="party-section">
      <h2>ضيف طبق</h2>
      <input
        type="search"
        aria-label="دوّر على طبق تضيفه"
        placeholder="دوّر على طبق: كشري، pasta…"
        maxLength={200}
        value={text}
        onChange={(e) => setText(e.target.value)}
      />
      {shown?.error && <ErrorMessage>{shown.error}</ErrorMessage>}
      {shown?.items?.length === 0 && <p className="hint">مفيش أطباق بالاسم ده.</p>}
      {shown?.items && shown.items.length > 0 && (
        <ul className="item-list">
          {shown.items.map((dish) => (
            <li key={dish.id}>
              <DishImage url={dish.imageUrl} name={dish.nameAr} />
              <Link to={`/dishes/${dish.id}`}>{dish.nameAr}</Link>
              <div className="item-actions">
                <button type="button" disabled={busy || mine.has(dish.id)} onClick={() => onAdd(dish.id)}>
                  {mine.has(dish.id) ? 'مضاف' : 'ضيف'}
                </button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
