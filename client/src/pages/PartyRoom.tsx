import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError, api, errorMessage } from '../api/client'
import type { DishSummary, PagedResult, Party, PartyCartItem, PartyParticipant } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { getToken } from '../auth/session'
import { Dialog } from '../components/Dialog'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { Icon } from '../components/Icon'
import { ErrorMessage, Loading } from '../components/Message'
import { PartyTray } from '../components/PartyTray'
import { nameFit } from '../fit'
import { forgetGuestToken, partyToken, usePartyHub } from '../party'
import { JoinParty } from './JoinParty'

type State = { key: string; party?: Party; error?: unknown; removedFrom?: string }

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
        setState((old) => {
          const inside = old.key === key && old.party !== undefined
          if (inside && !lost) return old
          // We were inside and now we are not a member: the host took us out.
          return { key, error, removedFrom: inside && status !== 401 ? code : old.removedFrom }
        })
      })
    return () => controller.abort()
  }, [code, token, key, loggedIn, version])

  const current = state.key === key ? state : { key }
  usePartyHub(code, token, current.party !== undefined, reload)

  const status = current.error instanceof ApiError ? current.error.status : -1
  const needsJoin = !token || (loggedIn && status === 403)
  if (needsJoin) {
    return <JoinParty code={code} removed={state.removedFrom === code} onJoined={() => setAttempt((a) => a + 1)} />
  }
  if (current.party) return <Room party={current.party} token={token} reload={reload} />
  if (current.error === undefined) return <Loading />
  if (loggedIn && status === 404) {
    return <EmptyState title="اللمّة دي مش موجودة."><Link to="/" className="button primary">ارجع للرئيسية</Link></EmptyState>
  }
  return <ErrorMessage onRetry={reload}>{errorMessage(current.error, { 401: 'مش قادرين نتأكد إنك في اللمّة. سجّل دخولك تاني.' })}</ErrorMessage>
}

/** A name in a sentence. A guest can write any name, so it always says that they are a guest. */
const nameOf = (p: PartyParticipant) => (p.isGuest ? `${p.name} (ضيف)` : p.name)

type RoomProps = { party: Party; token: string; reload: () => void }
type Ask = 'decide' | 'end' | 'add'

function Room({ party, token, reload }: RoomProps) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [copied, setCopied] = useState(false)
  const [selectedId, setSelectedId] = useState<string>()
  const [ask, setAsk] = useState<Ask>() // which dialog is open
  const [leaving, setLeaving] = useState<PartyParticipant>() // who the host is about to take out
  const link = `${window.location.origin}/party/${party.code}`
  const names = new Map(party.participants.map((p) => [p.id, nameOf(p)]))
  const hostName = party.participants.find((p) => p.isHost)?.name

  // Most wanted first. The chosen plate may be gone after a live update, so fall back to the first.
  const dishes = party.cart.toSorted((a, b) => b.count - a.count)
  const selected = dishes.find((d) => d.dishId === selectedId) ?? dishes[0]
  const closeDialog = () => setAsk(undefined)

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

  const decide = (item: PartyCartItem) =>
    run(async () => {
      await api(`/api/parties/${party.code}/decide`, { method: 'POST', body: { dishId: item.dishId }, token })
    }, { 400: 'الطبق ده مش في سلة اللمّة.', 403: 'ده لصاحب اللمّة بس.', 409: 'اللمّة خلصت.' })

  const end = () =>
    run(async () => {
      await api(`/api/parties/${party.code}/end`, { method: 'POST', token })
    }, { 403: 'ده لصاحب اللمّة بس.', 409: 'اللمّة خلصت.' })

  const hostOnly = { 403: 'ده لصاحب اللمّة بس.', 409: 'اللمّة خلصت.' }

  const remove = (person: PartyParticipant) =>
    run(async () => {
      await api(`/api/parties/${party.code}/participants/${person.id}`, { method: 'DELETE', token })
    }, { ...hostOnly, 404: 'الشخص ده مش في اللمّة خلاص.' })

  const setLocked = (locked: boolean) =>
    run(async () => {
      await api(`/api/parties/${party.code}/lock`, { method: locked ? 'PUT' : 'DELETE', token })
    }, hostOnly)

  async function copy() {
    try {
      await navigator.clipboard.writeText(link)
      setCopied(true)
      setTimeout(() => setCopied(false), 2000)
    } catch {
      setError('مقدرناش ننسخ اللينك. انسخه بإيدك من الخانة.')
    }
  }

  if (party.status === 'Decided') return <Decided party={party} />
  if (party.status === 'Ended') {
    return (
      <EmptyState title="اللمّة خلصت">
        <p className="hint">ما اخترتوش طبق المرة دي.</p>
        {party.isHost && <Link to="/party/new" className="button primary">ابدأ لمّة جديدة</Link>}
        <Link to="/" className="button">ارجع للرئيسية</Link>
      </EmptyState>
    )
  }

  return (
    <div className="party">
      <PartyTray
        dishes={dishes} selected={selected} participants={party.participants} myId={party.myParticipantId}
        onSelect={setSelectedId}
      />

      <section className="panel party-panel">
        <header className="party-head">
          <h1>{party.isHost ? 'لمّة' : `لمّة ${hostName ?? ''}`}</h1>
          <button type="button" onClick={() => void copy()}>
            <Icon name={copied ? 'check' : 'link'} /> {copied ? 'اتنسخ' : 'انسخ اللينك'}
          </button>
        </header>
        <input readOnly dir="ltr" aria-label="لينك اللمّة" value={link} onFocus={(e) => e.target.select()} />
        {error && <ErrorMessage>{error}</ErrorMessage>}

        {!selected ? (
          <p className="hint">لسه محدش اختار حاجة. ضيف أول طبق.</p>
        ) : (
          <>
            <ul className="party-dishes" aria-label="الأطباق المختارة">
              {dishes.map((item) => (
                <li key={item.dishId}>
                  <button type="button" className="bare" aria-pressed={item === selected} onClick={() => setSelectedId(item.dishId)}>
                    <DishImage url={item.imageUrl} name={item.nameAr} />
                    <span className="item-name">{item.nameAr}</span>
                    <span className="party-count" aria-label={`${item.count} عايزينه`}>{item.count}</span>
                  </button>
                </li>
              ))}
            </ul>
            <div className="party-selected">
              <h2>{selected.nameAr}</h2>
              <p className="hint">
                {selected.count} من {party.participants.length} عايزين الطبق ده:{' '}
                {selected.addedBy.map((id) => (id === party.myParticipantId ? 'إنت' : names.get(id) ?? '؟')).join('، ')}
              </p>
              <Link to={`/dishes/${selected.dishId}`} className="text-link">المكونات والطريقة</Link>
            </div>
            <div className="party-actions">
              {selected.addedByMe ? (
                <button type="button" disabled={busy} onClick={() => removeMine(selected.dishId)}>شيل اختياري</button>
              ) : (
                <button type="button" className={party.isHost ? '' : 'primary'} disabled={busy} onClick={() => add(selected.dishId)}>وأنا كمان</button>
              )}
              {party.isHost && (
                <button type="button" className="hot" disabled={busy} onClick={() => setAsk('decide')}>هناكل ده</button>
              )}
            </div>
          </>
        )}

        <section className="party-people">
          <h2>مين في اللمّة</h2>
          {party.joinLocked && <p className="hint">الباب مقفول: محدش جديد يقدر يدخل.</p>}
          <ul>
            {party.participants.map((p) => (
              <li key={p.id}>
                <span>{p.name}</span>
                <span className="hint">
                  {[p.id === party.myParticipantId && 'إنت', p.isHost && 'صاحب اللمّة', p.isGuest && 'ضيف'].filter(Boolean).join('، ')}
                </span>
                {party.isHost && !p.isHost && (
                  <button type="button" className="quiet" disabled={busy} aria-label={`شيل ${p.name}`} onClick={() => setLeaving(p)}>شيل</button>
                )}
              </li>
            ))}
          </ul>
          {party.isHost && (
            <button type="button" disabled={busy} onClick={() => void setLocked(!party.joinLocked)}>
              {party.joinLocked ? 'افتح الباب' : 'اقفل الباب'}
            </button>
          )}
        </section>

        <div className="party-actions">
          <button type="button" className={selected ? 'quiet' : 'primary'} onClick={() => setAsk('add')}><Icon name="plus" /> ضيف طبق</button>
          {party.isHost && <button type="button" className="danger" disabled={busy} onClick={() => setAsk('end')}>خلّص اللمّة</button>}
        </div>
        {!party.isHost && <p className="hint">صاحب اللمّة هو اللي بيقرر. لما يختار، هيظهر هنا.</p>}
      </section>

      {ask === 'add' && (
        <Dialog label="ضيف طبق" onClose={closeDialog}>
          <AddDish
            cart={party.cart} busy={busy}
            // The dialog closes first, so an error from the server is not hidden behind it.
            onAdd={(dishId) => { closeDialog(); setSelectedId(dishId); void add(dishId) }}
          />
          <button type="button" onClick={closeDialog}>ارجع للّمة</button>
        </Dialog>
      )}
      {ask === 'decide' && selected && (
        <Dialog label="متأكد؟" onClose={closeDialog}>
          <h2>متأكد؟</h2>
          <p>هيتسجّل إنكم أكلتوا {selected.nameAr}. مفيش تراجع.</p>
          {/* First, so it gets the focus: pressing Enter twice does not decide. */}
          <button type="button" onClick={closeDialog}>لسه بنفكر</button>
          <button type="button" className="hot" onClick={() => { closeDialog(); void decide(selected) }}>أيوه، هناكل {selected.nameAr}</button>
        </Dialog>
      )}
      {leaving && (
        <Dialog label={`تشيل ${leaving.name}؟`} onClose={() => setLeaving(undefined)}>
          <h2>تشيل {leaving.name}؟</h2>
          <p>الاسم ده هيخرج من اللمّة، واختياراته هتتشال.</p>
          {!party.joinLocked && <p className="hint">اللينك لسه شغال. عشان تمنع الرجوع، اقفل الباب كمان.</p>}
          <button type="button" className="primary" onClick={() => setLeaving(undefined)}>لأ، ارجع</button>
          <button type="button" className="danger" onClick={() => { setLeaving(undefined); void remove(leaving) }}>شيل من اللمّة</button>
        </Dialog>
      )}
      {ask === 'end' && (
        <Dialog label="تخلّص اللمّة؟" onClose={closeDialog}>
          <h2>تخلّص اللمّة؟</h2>
          <p>اللمّة هتقفل عند الكل من غير ما تختاروا طبق.</p>
          <button type="button" className="primary" onClick={closeDialog}>كمّل اللمّة</button>
          <button type="button" className="danger" onClick={() => { closeDialog(); void end() }}>خلّص اللمّة</button>
        </Dialog>
      )}
    </div>
  )
}

/** The whole screen says what was chosen. */
function Decided({ party }: { party: Party }) {
  const dish = party.decidedDish
  const isGuest = party.participants.find((p) => p.id === party.myParticipantId)?.isGuest
  const people = party.participants.map((p) => (p.id === party.myParticipantId ? 'إنت' : nameOf(p))).join('، ')

  return (
    <section className="decided" role="status">
      <h1>اللمّة اتحسمت</h1>
      {dish && (
        <>
          <p className="decided-name" style={nameFit(`هناكل ${dish.nameAr}`)}>هناكل {dish.nameAr}</p>
          <DishImage url={dish.imageUrl} name={dish.nameAr} />
        </>
      )}
      <p>{people}</p>
      <div className="decided-actions">
        {!isGuest && <Link to="/history" className="button">شوف أكلت إيه</Link>}
        {dish && <Link to={`/dishes/${dish.dishId}`} className="button on-blue">افتح الطريقة</Link>}
      </div>
    </section>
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
    <>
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
        <ul className="add-results">
          {shown.items.map((dish) => (
            <li key={dish.id}>
              <DishImage url={dish.imageUrl} name={dish.nameAr} />
              <span className="item-name">{dish.nameAr}</span>
              <button type="button" className="primary" disabled={busy || mine.has(dish.id)} onClick={() => onAdd(dish.id)}>
                {mine.has(dish.id) ? 'مضاف' : 'ضيف'}
              </button>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
