import { HubConnectionBuilder } from '@microsoft/signalr'
import { useEffect, useRef } from 'react'
import { ApiError, api, baseUrl } from './api/client'
import type { JoinResult } from './api/types'

// A guest's token for each party, kept in this browser only. It is kept after the party closes,
// so the guest can still see what was decided.

type StoredGuest = { token: string; expiresAtUtc: string; participantId: string }

const keyPrefix = 'aklena.party.'
const keyFor = (code: string) => keyPrefix + code

/** The guest token for this party, or null when there is none or it has expired. */
export function getGuestToken(code: string): string | null {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(keyFor(code)) ?? 'null')
    const saved = value as Partial<StoredGuest> | null
    if (saved && typeof saved.token === 'string' && typeof saved.expiresAtUtc === 'string') {
      if (new Date(saved.expiresAtUtc).getTime() > Date.now()) return saved.token
    }
  } catch {
    // a broken value is the same as no value
  }
  forgetGuestToken(code)
  return null
}

/** Saves the token after a visitor joins. A logged-in user gets no guest token, so nothing is saved. */
export function saveGuestToken(code: string, joined: JoinResult): void {
  if (!joined.guestToken || !joined.guestTokenExpiresAtUtc) return
  const saved: StoredGuest = {
    token: joined.guestToken,
    expiresAtUtc: joined.guestTokenExpiresAtUtc,
    participantId: joined.participantId,
  }
  localStorage.setItem(keyFor(code), JSON.stringify(saved))
}

export function forgetGuestToken(code: string): void {
  localStorage.removeItem(keyFor(code))
}

/** For the logout: the next person on this device must not open a party in someone else's name (D-98). */
export function forgetAllGuestTokens(): void {
  // Object.keys makes a list first, so deleting does not skip the next key.
  for (const key of Object.keys(localStorage)) {
    if (key.startsWith(keyPrefix)) localStorage.removeItem(key)
  }
}

/** The token for party requests: the logged-in user's, otherwise the guest's. Null when neither. */
export function partyToken(code: string, userToken: string | null): string | null {
  return userToken ?? getGuestToken(code)
}

/** How long to wait before try number `tries` + 1: 1, 2, 4… seconds, at most 30. */
const retryDelay = (tries: number) => Math.min(30_000, 1000 * 2 ** tries)

/** The server does not let us in, so trying again does not help. */
const isRefused = (error: unknown) => error instanceof ApiError && [401, 403, 404].includes(error.status)

/**
 * Live updates: the server says "PartyChanged" and `onChanged` reloads the party.
 * Connects only while `enabled` (the party loaded fine) and disconnects when the page goes away.
 * Until then it never gives up, however long the server is away.
 */
export function usePartyHub(code: string, token: string | null, enabled: boolean, onChanged: () => void) {
  // The latest callback lives in a ref, so a new function on every render does not rebuild the connection.
  const onChangedRef = useRef(onChanged)
  useEffect(() => {
    onChangedRef.current = onChanged
  })

  useEffect(() => {
    if (!enabled || !token) return
    let over = false

    // A WebSocket carries its token in the URL, and URLs end up in logs. So the hub has its own token that lives
    // for one minute. SignalR calls this again for every (re)connect, so never keep the answer.
    // SignalR turns our error into its own, so a refusal is remembered here.
    let refused = false
    const hubToken = async () => {
      try {
        return (await api<{ token: string }>('/api/parties/hub-token', { method: 'POST', token })).token
      } catch (error) {
        if (!over && isRefused(error)) {
          refused = true
          onChangedRef.current() // loading the party says why
        }
        throw error
      }
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/party`, { accessTokenFactory: hubToken, withCredentials: false })
      // Without this, SignalR gives up after four tries (about 40 seconds).
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: ({ previousRetryCount: tries }) =>
          refused ? null : tries === 0 ? 0 : retryDelay(tries - 1),
      })
      .build()

    const watch = () => connection.invoke('Watch', code)
    connection.on('PartyChanged', () => onChangedRef.current())
    connection.onreconnected(() => {
      // After a drop the server forgot us, and we may have missed changes.
      watch().catch(() => {})
      onChangedRef.current()
    })

    // SignalR repeats a lost connection by itself, but not a first try that failed.
    let timer: number | undefined
    async function start(tries: number) {
      try {
        await connection.start()
      } catch {
        if (!over && !refused) timer = window.setTimeout(() => void start(tries + 1), retryDelay(tries))
        return
      }
      watch().catch(() => {})
      // Something may have changed while we were trying.
      if (tries > 0) onChangedRef.current()
    }
    void start(0)

    // React dev mode runs this effect twice: stopping a connection that is still starting is fine.
    return () => {
      over = true
      window.clearTimeout(timer)
      connection.stop().catch(() => {})
    }
  }, [code, token, enabled])
}

/** What a person sees when the server does not know them in this party. */
export const notInPartyText = 'مش قادرين نتأكد إنك في اللمّة. حدّث الصفحة.'

/** Texts for a failed write to the party cart (the same for the room and the dish pages). */
export const cartErrors: Record<number, string> = {
  400: 'سلة اللمّة وصلت 30 طبق.',
  401: notInPartyText,
  403: 'مش مسموح لك بده.',
  404: 'الطبق ده مش موجود.',
  409: 'اللمّة خلصت.',
}

/** Removing your own pick: a 404 means it was already gone. */
export const removeMineErrors: Record<number, string> = { ...cartErrors, 404: 'اختيارك ده اتشال قبل كده.' }

/** Adds the dish to the party cart (PUT) or removes the caller's own pick (DELETE). */
export const writeCart = (code: string, token: string, method: 'PUT' | 'DELETE', dishId: string) =>
  api(`/api/parties/${code}/cart/${dishId}`, { method, token })
