import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { api } from '../api/client'
import type { CartItem } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { CartContext } from './CartContext'

export function CartProvider({ children }: { children: ReactNode }) {
  const { role } = useAuth()
  const loggedIn = role !== null
  const [ids, setIds] = useState<string[]>([])
  const lastRequest = useRef(0)

  const refresh = useCallback(() => {
    if (!loggedIn) return
    const request = ++lastRequest.current
    api<CartItem[]>('/api/cart')
      .then((items) => {
        // Two quick changes make two requests: only the newest answer counts.
        if (request === lastRequest.current) setIds(items.map((i) => i.dishId))
      })
      .catch(() => {}) // only the number in the header; the cart page shows its own errors
  }, [loggedIn])

  /** Empties the number, and ignores any answer still on its way. */
  const forget = useCallback(() => {
    lastRequest.current++
    setIds([])
  }, [])

  useEffect(() => {
    refresh()
    return forget // logging out: the next user must not see this one's cart
  }, [refresh, forget])

  return <CartContext value={{ ids, refresh }}>{children}</CartContext>
}
