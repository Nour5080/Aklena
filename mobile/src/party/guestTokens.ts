import { getItem, setItem } from 'expo-secure-store'
import type { JoinResult } from '@/shared/types'

// A guest's token for each party, encrypted on this phone, with the rules of client/src/party.ts. It is kept after
// the party closes, so the guest can still see what was decided.

type StoredGuest = { token: string; expiresAtUtc: string }

const keyFor = (code: string) => `aklena.party.${code}`
/** The secure storage cannot list its keys, so the codes of the saved tokens are kept in one more entry. */
const codesKey = 'aklena.parties'

function read(key: string): unknown {
  try {
    return JSON.parse(getItem(key) || 'null')
  } catch {
    return null // a broken value is the same as no value
  }
}

function readCodes(): string[] {
  const codes = read(codesKey)
  return Array.isArray(codes) ? codes.filter((code) => typeof code === 'string') : []
}

/** The guest token for this party, or null when there is none or it has expired. */
export function getGuestToken(code: string): string | null {
  const saved = read(keyFor(code)) as Partial<StoredGuest> | null
  if (saved === null) return null
  if (typeof saved.token === 'string' && typeof saved.expiresAtUtc === 'string'
    && new Date(saved.expiresAtUtc).getTime() > Date.now()) return saved.token
  forgetGuestToken(code)
  return null
}

/** Saves the token after a visitor joins. A logged-in user gets no guest token, so nothing is saved. */
export function saveGuestToken(code: string, joined: JoinResult): void {
  if (!joined.guestToken || !joined.guestTokenExpiresAtUtc) return
  // The code first: a token that is not in the list would stay after a logout.
  setItem(codesKey, JSON.stringify([...new Set([...readCodes(), code])]))
  const saved: StoredGuest = { token: joined.guestToken, expiresAtUtc: joined.guestTokenExpiresAtUtc }
  setItem(keyFor(code), JSON.stringify(saved))
}

export function forgetGuestToken(code: string): void {
  setItem(keyFor(code), '') // overwritten, not deleted: see clearToken in auth/session.ts
  setItem(codesKey, JSON.stringify(readCodes().filter((other) => other !== code)))
}

/** For the logout: the next person on this phone must not open a party in someone else's name (D-98). */
export function forgetAllGuestTokens(): void {
  for (const code of readCodes()) setItem(keyFor(code), '')
  setItem(codesKey, '')
}
