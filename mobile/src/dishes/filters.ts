import { toHave } from '@/shared/fridge'

/** What the list is asked for. An empty text means "any". `fridge`: put the dishes I can make first. */
export type Filters = {
  search: string
  region: string
  cuisineId: string
  maxMinutes: string
  effort: string
  meal: string
  fridge: boolean
}

export const noFilters: Filters = { search: '', region: '', cuisineId: '', maxMinutes: '', effort: '', meal: '', fridge: false }

/** The query of `/api/dishes`, without the page. */
export function dishQuery({ fridge, ...texts }: Filters, fridgeIds: number[]): string {
  const query = new URLSearchParams()
  for (const [name, value] of Object.entries(texts)) if (value) query.set(name, value)
  if (fridge && fridgeIds.length > 0) query.set('have', toHave(fridgeIds))
  return query.toString()
}

/** How many filters of the filter window are on. */
export const activeCount = ({ region, cuisineId, maxMinutes, effort, meal }: Filters): number =>
  [region, cuisineId, maxMinutes, effort, meal].filter(Boolean).length
