import { createContext, useContext } from 'react'
import type { PartyCartItem } from '@/shared/types'

export type PartyPick = ReturnType<typeof picksIn> & {
  code: string
  /** A write is on its way: one at a time. */
  busy: boolean
  /** Adds the dish to the party, or takes the caller's own pick back. */
  toggle: (dishId: string) => void
}

/** Set by the screens inside a party; null everywhere else, so the same dish screens work outside a party. */
export const PartyPickContext = createContext<PartyPick | null>(null)

export const usePartyPick = () => useContext(PartyPickContext)

export const picksIn = (cart: PartyCartItem[]) => ({
  /** Ids of the dishes the caller picked. */
  mine: new Set(cart.filter((item) => item.addedByMe).map((item) => item.dishId)),
  /** How many people picked each dish. */
  counts: new Map(cart.map((item) => [item.dishId, item.count])),
})
