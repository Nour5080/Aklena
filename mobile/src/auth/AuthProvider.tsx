import { useEffect, useSyncExternalStore, type ReactNode } from 'react'
import { AppState } from 'react-native'
import { api } from '@/api/client'
import { AuthContext } from './AuthContext'
import { renew } from './renew'
import { clearToken, getToken, onTokenChange, readExpiry, readRole, readUserId, saveToken, shouldRenew } from './session'

type LoginAnswer = { accessToken: string }

async function login(email: string, password: string) {
  clearToken() // an old token must not travel with the login request
  const { accessToken } = await api<LoginAnswer>('/api/auth/login', { method: 'POST', body: { email, password } })
  saveToken(accessToken)
}

async function changePassword(currentPassword: string, newPassword: string) {
  const { accessToken } = await api<LoginAnswer>('/api/auth/change-password', {
    method: 'POST',
    body: { currentPassword, newPassword },
  })
  saveToken(accessToken)
}

/** At the start, and each time the app comes back to the front. */
function check() {
  const expiry = readExpiry()
  if (expiry !== null && expiry <= Date.now()) clearToken()
  else if (shouldRenew(Date.now())) void renew()
}

export function AuthProvider({ children }: { children: ReactNode }) {
  // Everything follows the token, so whoever changes it (a login, a 401, a renewal) changes the screens too.
  const token = useSyncExternalStore(onTokenChange, getToken)

  useEffect(() => {
    check()
    const listening = AppState.addEventListener('change', (state) => {
      if (state === 'active') check()
    })
    return () => listening.remove()
  }, [])

  // Logs out when the token expires while the app is open. Otherwise the public pages would quietly show the
  // visitor view while the rest still says "logged in".
  useEffect(() => {
    const expiry = readExpiry()
    if (expiry === null) return
    const timer = setTimeout(check, Math.min(expiry - Date.now(), 2 ** 31 - 1)) // setTimeout's maximum
    return () => clearTimeout(timer)
  }, [token])

  return (
    <AuthContext value={{ role: readRole(), userId: readUserId(), login, changePassword, logout: clearToken }}>
      {children}
    </AuthContext>
  )
}
