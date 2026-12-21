const storageKey = 'aklena.token'

// localStorage survives closing the browser, but any script on the page can read it.
// Accepted for now: the app loads no third-party scripts.
export const getToken = () => localStorage.getItem(storageKey)
export const saveToken = (token: string) => localStorage.setItem(storageKey, token)
export const clearToken = () => localStorage.removeItem(storageKey)

/**
 * Reads the role from the token, or null if there is no valid session.
 * This only decides what to show. The API checks the token itself on every request.
 */
export function readRole(): string | null {
  const claims = readClaims()
  if (!claims) return null
  return claims.exp * 1000 <= Date.now() ? null : claims.role
}

/** Who the token belongs to (its `sub`), or null if there is no valid session. */
export function readUserId(): string | null {
  const claims = readClaims()
  if (!claims || claims.exp * 1000 <= Date.now()) return null
  return typeof claims.sub === 'string' ? claims.sub : null
}

/** When the token stops working, in milliseconds since 1970; null without a token. */
export function readExpiry(): number | null {
  const claims = readClaims()
  return claims ? claims.exp * 1000 : null
}

function readClaims(): { role: string; exp: number; sub?: unknown } | null {
  const payload = getToken()?.split('.')[1]
  if (!payload) return null

  try {
    return JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')))
  } catch {
    return null
  }
}
