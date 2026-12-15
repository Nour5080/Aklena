import { createContext, useContext } from 'react'

export type Auth = {
  role: string | null
  login: (email: string, password: string) => Promise<void>
  /** Logs out every other device. This one goes on with the new token from the answer. */
  changePassword: (currentPassword: string, newPassword: string) => Promise<void>
  logout: () => void
}

// Context shares one value with every component, without passing it down by hand.
export const AuthContext = createContext<Auth | null>(null)

export function useAuth(): Auth {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('useAuth must be used inside AuthProvider.')
  return auth
}
