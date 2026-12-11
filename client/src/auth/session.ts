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
  const payload = getToken()?.split('.')[1]
  if (!payload) return null

  try {
    const claims = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')))
    const expired = claims.exp * 1000 <= Date.now()
    return expired ? null : claims.role
  } catch {
    return null
  }
}
