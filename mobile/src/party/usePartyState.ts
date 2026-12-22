import { useEffect, useState } from 'react'
import { api } from '@/api/client'
import { useAuth } from '@/auth/AuthContext'
import { getToken } from '@/auth/session'
import { ApiError } from '@/shared/errors'
import type { Party } from '@/shared/types'
import { forgetGuestToken, getGuestToken } from './guestTokens'

type State = { key: string; party?: Party; error?: unknown; removedFrom?: string }

/**
 * Loads the party with the caller's token: the login's, otherwise the guest's. The rules are the ones of
 * client/src/usePartyState.ts.
 */
export function usePartyState(code: string) {
  const { userId } = useAuth()
  const loggedIn = userId !== null
  const token = loggedIn ? getToken() : getGuestToken(code)

  // `attempt` changes after joining; `version` changes to load the same party again.
  const [attempt, setAttempt] = useState(0)
  const [version, setVersion] = useState(0)
  const [state, setState] = useState<State>({ key: '' })
  const key = `${code}|${token ?? ''}|${attempt}`

  // An answer for an older key does not count, as in useApi.
  useEffect(() => {
    if (!token) return
    const controller = new AbortController()
    // A login's token is not passed in, so that a 401 to it logs out as everywhere else.
    api<Party>(`/api/parties/${code}`, { token: loggedIn ? undefined : token, signal: controller.signal })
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
  }, [code, token, key, loggedIn, version])

  const current = state.key === key ? state : { key }
  return {
    loggedIn,
    token,
    party: current.party,
    error: current.error,
    /** They were in the party until the host took them out. */
    removed: state.removedFrom === code,
    reload: () => setVersion((v) => v + 1),
    /** Call after joining: loads the party again with the new token. */
    rejoin: () => setAttempt((a) => a + 1),
  }
}
