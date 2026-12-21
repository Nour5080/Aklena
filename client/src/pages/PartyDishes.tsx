import { useState } from 'react'
import { Link, Navigate, Outlet, useParams } from 'react-router-dom'
import { ApiError, errorMessage } from '../api/client'
import { ErrorMessage, Loading } from '../components/Message'
import { PartyPickProvider } from '../PartyPickProvider'
import { usePartyState } from '../usePartyState'

/** Browsing the dishes from inside a party: the same pages as outside, with a bar and add buttons. */
export function PartyDishes() {
  const { code = '' } = useParams()
  const { token, party, error, removed, reload } = usePartyState(code)
  const [pickError, setPickError] = useState<string>()

  const back = <Navigate to={`/party/${code}`} replace state={{ removed }} />
  // That page shows the join form, or what was decided.
  if (!token || removed) return back
  if (party) {
    if (party.status !== 'Open') return back
    const hostName = party.participants.find((p) => p.isHost)?.name

    return (
      <>
        <div className="party-bar">
          <div className="party-bar-row">
            <p className="party-bar-text">{party.isHost ? 'بتختار للمّة' : `بتختار للمّة ${hostName ?? ''}`}</p>
            <span className="party-bar-count">الأطباق: {party.cart.length}</span>
            <Link to={`/party/${code}`} className="button primary">ارجع للّمة</Link>
          </div>
          {pickError && <p className="party-bar-error" role="alert">{pickError}</p>}
        </div>
        <PartyPickProvider code={code} token={token} cart={party.cart} reload={reload} onError={setPickError}>
          <Outlet />
        </PartyPickProvider>
      </>
    )
  }
  if (error === undefined) return <Loading />
  const status = error instanceof ApiError ? error.status : -1
  if (status === 401 || status === 403 || status === 404) return back
  return <ErrorMessage onRetry={reload}>{errorMessage(error)}</ErrorMessage>
}
