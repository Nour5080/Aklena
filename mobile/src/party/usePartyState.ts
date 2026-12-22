import { useCallback, useEffect, useState } from 'react'
import { api } from '@/api/client'
import { useAuth } from '@/auth/AuthContext'
import { ApiError } from '@/shared/errors'
import type { Party } from '@/shared/types'
import { useOnReturn } from '@/useOnReturn'
import { forgetGuestToken, getGuestToken } from './guestTokens'
import { usePartyHub } from './usePartyHub'

type State = { key: string; party?: Party; error?: unknown; removedFrom?: string }

/**
 * Loads the party and keeps it fresh (live updates, `reload`), with the rules of client/src/usePartyState.ts.
 * The room and the dish screens inside a party both use it.
 */
export function usePartyState(code: string) {
  const { userId } = useAuth()
  const loggedIn = userId !== null
  // Undefined for a logged-in user: then `api` sends the login's token, and a 401 to it logs out as everywhere else.
  const guestToken = loggedIn ? undefined : getGuestToken(code) ?? undefined
  const known = loggedIn || guestToken !== undefined

  // `attempt` changes after joining; `version` changes to load the same party again.
  const [attempt, setAttempt] = useState(0)
  const [version, setVersion] = useState(0)
  const [state, setState] = useState<State>({ key: '' })
  // The person, not the login's token: that one is renewed while the room is open (D-103).
  const key = `${code}|${userId ?? ''}|${guestToken ?? ''}|${attempt}`
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  // An answer for an older key does not count, as in useApi.
  useEffect(() => {
    if (!known) return
    const controller = new AbortController()
    api<Party>(`/api/parties/${code}`, { token: guestToken, signal: controller.signal })
      .then((party) => {
        if (!controller.signal.aborted) setState({ key, party })
      })
      .catch((error) => {
        if (controller.signal.aborted) return
        const status = error instanceof ApiError ? error.status : -1
        // A guest whose token the server refuses is not in this party any more.
        if (!loggedIn && (status === 401 || status === 404)) forgetGuestToken(code)
        // A failed reload keeps the room on the screen, unless we were thrown out.
        const lost = status === 401 || status === 403 || status === 404
        setState((old) => {
          const inside = old.key === key && old.party !== undefined
          if (inside && !lost) return old
          // We were inside and now we are not a member: the host took us out.
          return { key, error, removedFrom: inside && status !== 401 ? code : old.removedFrom }
        })
      })
    return () => controller.abort()
  }, [code, known, guestToken, key, loggedIn, version])

  const current = state.key === key ? state : { key }
  // After the decision nothing changes any more.
  usePartyHub(code, guestToken, current.party?.status === 'Open', reload)
  useOnReturn(reload)

  return {
    loggedIn,
    /** Someone the server can know: a login, or a guest who joined on this phone. */
    known,
    guestToken,
    party: current.party,
    error: current.error,
    /** They were in the party until the host took them out. */
    removed: state.removedFrom === code,
    reload,
    /** Call after joining: loads the party again. */
    rejoin: () => setAttempt((a) => a + 1),
  }
}
