import type { Href } from 'expo-router'

/** The dish list, opened with some filters. `at` makes it a new list each time, even after its filters were changed. */
export function listLink(start: { cuisineId?: number; fridge?: boolean } = {}): Href {
  const query = new URLSearchParams({ at: String(Date.now()) })
  if (start.cuisineId !== undefined) query.set('cuisineId', String(start.cuisineId))
  if (start.fridge) query.set('fridge', '1')
  // The generated types only know the list as /dishes/index.
  return `/dishes?${query}` as Href
}
