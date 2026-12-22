import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { api } from '@/api/client'
import { useAuth } from '@/auth/AuthContext'
import type { CartItem } from '@/shared/types'
import { CartContext } from './CartContext'

export function CartProvider({ children }: { children: ReactNode }) {
  const { userId } = useAuth()
  const [ids, setIds] = useState<string[]>([])
  const lastRequest = useRef(0)

  const refresh = useCallback(() => {
    if (userId === null) return
    const request = ++lastRequest.current
    api<CartItem[]>('/api/cart')
      .then((items) => {
        // Two quick changes make two requests: only the newest answer counts.
        if (request === lastRequest.current) setIds(items.map((i) => i.dishId))
      })
      .catch(() => {}) // only the number on the tab; the cart screen shows its own errors
  }, [userId])

  /** Empties the number, and ignores any answer still on its way. */
  const forget = useCallback(() => {
    lastRequest.current++
    setIds([])
  }, [])

  useEffect(() => {
    refresh()
    return forget // another person, or nobody: they must not see this one's number
  }, [refresh, forget])

  return <CartContext value={{ ids, refresh }}>{children}</CartContext>
}
