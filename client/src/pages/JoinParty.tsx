import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { ApiError, api, errorMessage, hiddenNameMessage, isHiddenNameError } from '../api/client'
import type { JoinResult, PartyPreview } from '../api/types'
import { useApi } from '../api/useApi'
import tray from '../assets/tray.webp'
import { useAuth } from '../auth/AuthContext'
import { EmptyState } from '../components/EmptyState'
import { ErrorMessage, Loading } from '../components/Message'
import { saveGuestToken } from '../party'

/** Arabic text for a failed join. The server's English detail says which 409 it is. */
function joinError(error: unknown): string {
  if (isHiddenNameError(error)) return hiddenNameMessage
  if (error instanceof ApiError && error.status === 409) {
    if (error.message.includes('locked')) return 'صاحب اللمّة قفل الباب. محدش جديد يقدر يدخل دلوقتي.'
    if (error.message.includes('full')) return 'اللمّة كملت (20 واحد).'
    if (error.message.includes('closed')) return 'اللمّة دي خلصت.'
    if (error.message.includes('name')) return 'فيه حد في اللمّة باسم زي ده. اختار اسم تاني.'
  }
  return errorMessage(error, {
    400: 'الاسم لازم يكون من حرف لـ 30 حرف.',
    404: 'اللمّة دي مش موجودة.',
    409: 'مش هينفع تدخل اللمّة دي دلوقتي.',
  })
}

type Props = { code: string; /** They were in the party until the host took them out. */ removed: boolean; onJoined: () => void }

/** What a person sees before they are in the party. `onJoined` makes the room load. */
export function JoinParty({ code, removed, onJoined }: Props) {
  const { role } = useAuth()
  const preview = useApi<PartyPreview>(`/api/parties/${code}/preview`)
  const [name, setName] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const loggedIn = role !== null

  async function join(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    try {
      // A logged-in user sends no body; a visitor sends a name and gets a guest token back.
      const joined = await api<JoinResult>(`/api/parties/${code}/join`, {
        method: 'POST',
        body: loggedIn ? undefined : { guestName: name.trim() },
      })
      saveGuestToken(code, joined)
      onJoined()
    } catch (e) {
      setError(joinError(e))
      setBusy(false)
    }
  }

  if (preview.loading) return <Loading />
  if (preview.error !== undefined) {
    const notFound = preview.error instanceof ApiError && preview.error.status === 404
    return notFound
      ? <EmptyState title="اللمّة دي مش موجودة."><Link to="/" className="button primary">ارجع للرئيسية</Link></EmptyState>
      : <ErrorMessage onRetry={preview.reload}>{errorMessage(preview.error)}</ErrorMessage>
  }
  if (!preview.data) return null

  const { hostName, status, participantCount, joinLocked } = preview.data
  const closed = status !== 'Open'
  // Also when the door is locked: someone already in the party with an account can come back in.
  const loginLink = !loggedIn && (
    <p className="hint">
      عندك حساب؟ <Link to="/login" state={{ from: `/party/${code}` }}>سجّل دخولك</Link>
    </p>
  )

  return (
    <form className="panel party-door" onSubmit={join}>
      <img src={tray} alt="" width={200} height={200} />
      <h1>لمّة {hostName}</h1>
      <p className="hint">{participantCount} في اللمّة</p>
      {removed && !closed && <p>صاحب اللمّة خرّجك منها.</p>}
      {closed ? (
        <p className="message">اللمّة دي خلصت.</p>
      ) : joinLocked ? (
        <>
          <p>الباب مقفول. صاحب اللمّة هو اللي يقدر يفتحه.</p>
          <button type="button" onClick={preview.reload}>جرّب تاني</button>
          {loginLink}
        </>
      ) : (
        <>
          {error && <ErrorMessage>{error}</ErrorMessage>}
          {!loggedIn && (
            <label>
              اسمك
              <input required maxLength={30} autoComplete="nickname" value={name} onChange={(e) => setName(e.target.value)} />
            </label>
          )}
          <button type="submit" className="hot" disabled={busy || (!loggedIn && name.trim() === '')}>
            {busy ? 'بندخّلك…' : loggedIn ? 'ادخل اللمّة' : 'ادخل'}
          </button>
          {loginLink}
        </>
      )}
    </form>
  )
}
