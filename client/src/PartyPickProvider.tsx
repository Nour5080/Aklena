import { useMemo, useRef, useState, type ReactNode } from 'react'
import { errorMessage } from './api/client'
import type { PartyCartItem } from './api/types'
import { cartErrors, removeMineErrors, writeCart } from './party'
import { PartyPickContext } from './partyPick'

type Props = {
  code: string
  token: string
  cart: PartyCartItem[]
  reload: () => void
  /** Called with the text of a failed write, and with undefined when a new write starts. */
  onError: (text?: string) => void
  children: ReactNode
}

/** Lets the dish pages add to the party and remove the caller's own pick. */
export function PartyPickProvider({ code, token, cart, reload, onError, children }: Props) {
  const [busy, setBusy] = useState(false)
  const working = useRef(false) // blocks a second click before the state shows
  const mine = useMemo(() => new Set(cart.filter((i) => i.addedByMe).map((i) => i.dishId)), [cart])
  const counts = useMemo(() => new Map(cart.map((i) => [i.dishId, i.count])), [cart])

  /** Whatever the answer, we reload so the screen matches the server. */
  async function toggle(dishId: string) {
    if (working.current) return
    working.current = true
    setBusy(true)
    onError(undefined)
    const removing = mine.has(dishId)
    try {
      await writeCart(code, token, removing ? 'DELETE' : 'PUT', dishId)
    } catch (e) {
      onError(errorMessage(e, removing ? removeMineErrors : cartErrors))
    } finally {
      working.current = false
      setBusy(false)
      reload()
    }
  }

  return (
    <PartyPickContext value={{ code, mine, counts, busy, toggle: (id) => void toggle(id) }}>
      {children}
    </PartyPickContext>
  )
}
