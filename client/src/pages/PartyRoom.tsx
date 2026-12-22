import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { ApiError, api, errorMessage } from '../api/client'
import type { Party, PartyCartItem, PartyParticipant } from '../api/types'
import { Dialog } from '../components/Dialog'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { Icon } from '../components/Icon'
import { ErrorMessage, Loading } from '../components/Message'
import { PartyTray } from '../components/PartyTray'
import { nameFit } from '../fit'
import { cartErrors, notInPartyText, removeMineErrors, writeCart } from '../party'
import { usePartyState } from '../usePartyState'
import { JoinParty } from './JoinParty'

export function PartyRoom() {
  const { code = '' } = useParams()
  // Set when the host took them out while they were looking at the dishes.
  const removedWhileBrowsing = (useLocation().state as { removed?: boolean } | null)?.removed === true
  const { loggedIn, token, party, error, removed, reload, rejoin } = usePartyState(code)

  const status = error instanceof ApiError ? error.status : -1
  const needsJoin = !token || (loggedIn && status === 403)
  if (needsJoin) {
    return <JoinParty code={code} removed={removed || removedWhileBrowsing} onJoined={rejoin} />
  }
  if (party) return <Room party={party} token={token} reload={reload} />
  if (error === undefined) return <Loading />
  if (loggedIn && status === 404) {
    return <EmptyState title="اللمّة دي مش موجودة."><Link to="/" className="button primary">ارجع للرئيسية</Link></EmptyState>
  }
  return <ErrorMessage onRetry={reload}>{errorMessage(error, { 401: 'مش قادرين نتأكد إنك في اللمّة. سجّل دخولك تاني.' })}</ErrorMessage>
}

/** A name in a sentence. A guest can write any name, so it always says that they are a guest. */
const nameOf = (p: PartyParticipant) => (p.isGuest ? `${p.name} (ضيف)` : p.name)

type RoomProps = { party: Party; token: string; reload: () => void }
/** What the host is asked about. The dish is the one that was on the screen then, whatever others pick meanwhile. */
type Ask = { decide: PartyCartItem } | 'end'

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
      setError(errorMessage(e, { 401: notInPartyText, ...special }))
    } finally {
      setBusy(false)
      reload()
    }
  }

  const add = (dishId: string) => run(async () => { await writeCart(party.code, token, 'PUT', dishId) }, cartErrors)
  const removeMine = (dishId: string) => run(async () => { await writeCart(party.code, token, 'DELETE', dishId) }, removeMineErrors)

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
                    <DishImage url={item.imageUrl} name={item.nameAr} size="card" />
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
              <Link to={`/party/${party.code}/dishes/${selected.dishId}`} className="text-link">المكونات والطريقة</Link>
            </div>
            <div className="party-actions">
              {selected.addedByMe ? (
                <button type="button" disabled={busy} onClick={() => removeMine(selected.dishId)}>شيل اختياري</button>
              ) : (
                <button type="button" className={party.isHost ? '' : 'primary'} disabled={busy} onClick={() => add(selected.dishId)}>وأنا كمان</button>
              )}
              {party.isHost && (
                <button type="button" className="hot" disabled={busy} onClick={() => setAsk({ decide: selected })}>هناكل ده</button>
              )}
            </div>
          </>
        )}

        <section className="party-people">
          <h2>مين في اللمّة</h2>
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
        </section>

        <div className="party-actions">
          <Link to={`/party/${party.code}/dishes`} className={selected ? 'button quiet' : 'button primary'}>
            <Icon name="plus" /> اتصفّح الأطباق وضيف
          </Link>
          {party.isHost && <button type="button" className="danger" disabled={busy} onClick={() => setAsk('end')}>خلّص اللمّة</button>}
        </div>
        {!party.isHost && <p className="hint">صاحب اللمّة هو اللي بيقرر. لما يختار، هيظهر هنا.</p>}
      </section>

      {typeof ask === 'object' && (
        <Dialog label="متأكد؟" onClose={closeDialog}>
          <h2>متأكد؟</h2>
          <p>هيتسجّل إنكم أكلتوا {ask.decide.nameAr}. مفيش تراجع.</p>
          {/* First, so it gets the focus: pressing Enter twice does not decide. */}
          <button type="button" onClick={closeDialog}>لسه بنفكر</button>
          <button type="button" className="hot" onClick={() => { closeDialog(); void decide(ask.decide) }}>أيوه، هناكل {ask.decide.nameAr}</button>
        </Dialog>
      )}
      {leaving && (
        <Dialog label={`تشيل ${leaving.name}؟`} onClose={() => setLeaving(undefined)}>
          <h2>تشيل {leaving.name}؟</h2>
          <p>الاسم ده هيخرج من اللمّة، واختياراته هتتشال.</p>
          <p className="hint">اللينك لسه معاه، فيقدر يرجع بيه.</p>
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
