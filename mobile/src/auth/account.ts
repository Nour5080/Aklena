import { api } from '@/api/client'
import { errorMessage } from '@/shared/errors'
import { clearToken, isAlive, readUserId, saveToken } from './session'

type LoginAnswer = { accessToken: string }

class WrongClockError extends Error {}

export async function login(email: string, password: string): Promise<void> {
  clearToken() // an old token must not travel with the login request
  const { accessToken } = await api<LoginAnswer>('/api/auth/login', { method: 'POST', body: { email, password } })
  // A new token that has already expired: the phone's clock is far ahead (D-109).
  if (!isAlive(accessToken)) throw new WrongClockError()
  saveToken(accessToken)
}

/** Arabic text for a login that failed, as `errorMessage`. */
export const accountError = (error: unknown, special?: Record<number, string>): string =>
  error instanceof WrongClockError
    ? 'ساعة الموبايل أو تاريخه مش مظبوطين. ظبطهم وجرّب تاني.'
    : errorMessage(error, special)

// The answers below can arrive after the person logged out, or after someone else logged in: then they do not count
// (D-109). It compares people, not tokens: a renewal on the way changes the token of the same person (D-103).

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  const who = readUserId()
  const { accessToken } = await api<LoginAnswer>('/api/auth/change-password', {
    method: 'POST',
    body: { currentPassword, newPassword },
  })
  if (who !== null && readUserId() === who) saveToken(accessToken)
}

/** Cancels every token of this account on the server, so this phone is logged out too. */
export async function logoutEverywhere(): Promise<void> {
  const who = readUserId()
  await api('/api/auth/logout-everywhere', { method: 'POST' })
  if (readUserId() === who) clearToken()
}
