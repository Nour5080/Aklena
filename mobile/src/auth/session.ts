import { getItem, setItem } from 'expo-secure-store'
import { forgetAllGuestTokens } from '@/party/guestTokens'

const storageKey = 'aklena.token'
const listeners = new Set<() => void>()

// Encrypted by Android's Keystore. It is read once; after that the copy in memory answers.
let token: string | null | undefined

export function getToken(): string | null {
  if (token === undefined) {
    try {
      token = getItem(storageKey) || null
    } catch {
      token = null // the storage cannot be read any more: a new login fixes it
    }
  }
  return token
}

export function saveToken(value: string): void {
  setItem(storageKey, value)
  change(value)
}

/** Logs out on this phone: everything that shows who is logged in follows the token. */
export function clearToken(): void {
  if (getToken() === null) return
  forgetAllGuestTokens() // every way a login ends comes through here (D-98)
  change(null)
  // Overwritten, not deleted: deleting runs later, and could then take the token of the next login with it.
  setItem(storageKey, '')
}

/** Calls `listener` after every login, logout and renewal, until the returned function is called. */
export function onTokenChange(listener: () => void): () => void {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

function change(value: string | null) {
  token = value
  listeners.forEach((listener) => listener())
}

/**
 * The role in the token, or null if there is no valid session.
 * This only decides what to show. The API checks the token itself on every request.
 */
export const readRole = (): string | null => validClaims(Date.now())?.role ?? null

/** Who the token belongs to (its `sub`), or null if there is no valid session. */
export const readUserId = (): string | null => validClaims(Date.now())?.sub ?? null

/** When the token stops working, in milliseconds since 1970; null without a token. */
export function readExpiry(): number | null {
  const claims = readClaims()
  return claims ? claims.exp * 1000 : null
}

const day = 24 * 60 * 60 * 1000

/** Once a day is enough to stay logged in (D-103). The server refuses it to admins, so they do not ask. */
export function shouldRenew(now: number): boolean {
  const claims = validClaims(now)
  return claims !== null && claims.role !== 'Admin' && now - claims.iat * 1000 > day
}

type Claims = { sub: string; role: string; iat: number; exp: number }

function validClaims(now: number): Claims | null {
  const claims = readClaims()
  return claims && claims.exp * 1000 > now ? claims : null
}

function readClaims(): Claims | null {
  const payload = getToken()?.split('.')[1]
  if (!payload) return null
  try {
    return JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')))
  } catch {
    return null
  }
}
