import type { Href } from 'expo-router'

// The generated types only know these addresses with /index or [id] in them.

/**
 * The dish list, opened with some filters. `at` makes it a new list each time, even after its filters were changed.
 * With the code of a party it is the list inside that party (D-81).
 */
export function listLink(start: { cuisineId?: number; fridge?: boolean } = {}, partyCode?: string): Href {
  const query = new URLSearchParams({ at: String(Date.now()) })
  if (start.cuisineId !== undefined) query.set('cuisineId', String(start.cuisineId))
  if (start.fridge) query.set('fridge', '1')
  return `${base(partyCode)}?${query}` as Href
}

/** The page of a dish, inside the party when there is one. */
export const dishLink = (id: string, partyCode?: string) => `${base(partyCode)}/${encodeURIComponent(id)}` as Href

const base = (partyCode?: string) => (partyCode ? `/party/${partyCode}/dishes` : '/dishes')
