import { createContext, useContext } from 'react'

export type Auth = {
  role: string | null
  /** Who is logged in (the token's `sub`); null for a visitor. Changes when another person logs in. */
  userId: string | null
  login: (email: string, password: string) => Promise<void>
  /** Logs out every other device. This one goes on with the new token from the answer. */
  changePassword: (currentPassword: string, newPassword: string) => Promise<void>
  /** Logs out every device, this one too. */
  logoutEverywhere: () => Promise<void>
  logout: () => void
}

export const AuthContext = createContext<Auth | null>(null)

export function useAuth(): Auth {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('useAuth must be used inside AuthProvider.')
  return auth
}
