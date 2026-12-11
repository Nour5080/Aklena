import { useEffect, useState, type ReactNode } from 'react'
import { api, setUnauthorizedHandler } from '../api/client'
import { AuthContext } from './AuthContext'
import { clearToken, readRole, saveToken } from './session'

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

  return <AuthContext value={{ role, login, logout }}>{children}</AuthContext>
}
