import { useEffect, useState, type ReactNode } from 'react'
import { api, setUnauthorizedHandler } from '../api/client'
import { AuthContext } from './AuthContext'
import { clearToken, readExpiry, readRole, saveToken } from './session'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [role, setRole] = useState(readRole)

  async function login(email: string, password: string) {
    clearToken() // an old token must not travel with the login request
    const { accessToken } = await api<{ accessToken: string }>('/api/auth/login', {
      method: 'POST',
      body: { email, password },
    })
    saveToken(accessToken)
    setRole(readRole())
  }

  function logout() {
    clearToken()
    setRole(null)
  }

  useEffect(() => setUnauthorizedHandler(logout), [])

  // Logs out when the token expires. Otherwise the public pages would quietly show the visitor view
  // (the API ignores an expired token there) while the header still says "logged in".
  useEffect(() => {
    const expiry = readExpiry()
    if (role === null || expiry === null) return
    const timer = setTimeout(logout, Math.min(expiry - Date.now(), 2 ** 31 - 1)) // setTimeout's maximum
    return () => clearTimeout(timer)
  }, [role])

  return <AuthContext value={{ role, login, logout }}>{children}</AuthContext>
}
