import { api } from '@/api/client'
import { getToken, saveToken } from './session'

/**
 * Swaps the token for one that lasts 7 more days (D-103). When it fails, the old one goes on working and the next
 * time the app is opened tries again. A cancelled token (401) logs out, like any other request.
 */
export async function renew(): Promise<void> {
  const sent = getToken()
  if (!sent) return
  try {
    const { accessToken } = await api<{ accessToken: string }>('/api/auth/renew', { method: 'POST' })
    // The person may have logged out or changed the password meanwhile: then this answer must not come back to life.
    if (getToken() === sent) saveToken(accessToken)
  } catch {
    // See above.
  }
}
