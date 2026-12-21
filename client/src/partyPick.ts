import { createContext, useContext } from 'react'

export type PartyPick = {
  code: string
  /** Ids of the dishes the caller picked. */
  mine: Set<string>
  /** How many people picked each dish. */
  counts: Map<string, number>
  /** A write is on its way: one at a time. */
  busy: boolean
  /** Adds the dish to the party, or removes the caller's own pick. */
  toggle: (dishId: string) => void
}

/** Set by the pages inside a party; null everywhere else, so the same pages work outside a party. */
export const PartyPickContext = createContext<PartyPick | null>(null)

export const usePartyPick = () => useContext(PartyPickContext)
