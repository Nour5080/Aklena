import { useEffect, useState } from 'react'
import { ApiError, api } from './api/client'
import type { Party } from './api/types'
import { useAuth } from './auth/AuthContext'
import { getToken } from './auth/session'
import { forgetGuestToken, partyToken, usePartyHub } from './party'

type State = { key: string; party?: Party; error?: unknown; removedFrom?: string }

/**
 * Loads the party with the caller's party token and keeps it fresh (live updates, `reload`).
 * The room and the dish pages inside a party both use it.
 */
export function usePartyState(code: string) {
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

  return {
    loggedIn,
    token,
    party: current.party,
    error: current.error,
    /** They were in the party until the host took them out. */
    removed: state.removedFrom === code,
    reload,
    /** Call after joining: loads the party again with the new token. */
    rejoin: () => setAttempt((a) => a + 1),
  }
}
