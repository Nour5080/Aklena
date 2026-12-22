import { useEffect, useState, type ReactNode } from 'react'
import { api, setUnauthorizedHandler } from '../api/client'
import { forgetAllGuestTokens } from '../party'
import { AuthContext } from './AuthContext'
import { clearToken, readExpiry, readRole, readUserId, saveToken } from './session'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [role, setRole] = useState(readRole)
  const [userId, setUserId] = useState(readUserId)
  const [expiry, setExpiry] = useState(readExpiry)

  function start(token: string) {
    saveToken(token)
    setRole(readRole())
    setUserId(readUserId())
    setExpiry(readExpiry())
  }

  async function login(email: string, password: string) {
    clearToken() // an old token must not travel with the login request
    const { accessToken } = await api<{ accessToken: string }>('/api/auth/login', {
      method: 'POST',
      body: { email, password },
    })
    start(accessToken)
  }

  async function changePassword(currentPassword: string, newPassword: string) {
    const { accessToken } = await api<{ accessToken: string }>('/api/auth/change-password', {
      method: 'POST',
      body: { currentPassword, newPassword },
    })
    start(accessToken)
  }

  function logout() {
    clearToken()
    forgetAllGuestTokens()
    setRole(null)
    setUserId(null)
    setExpiry(null)
  }

  useEffect(() => setUnauthorizedHandler(logout), [])

  // Logs out when the token expires. Otherwise the public pages would quietly show the visitor view
  // (the API ignores an expired token there) while the header still says "logged in".
  useEffect(() => {
    if (role === null || expiry === null) return
    const timer = setTimeout(logout, Math.min(expiry - Date.now(), 2 ** 31 - 1)) // setTimeout's maximum
    return () => clearTimeout(timer)
  }, [role, expiry])

  return <AuthContext value={{ role, userId, login, changePassword, logout }}>{children}</AuthContext>
}
