import { api } from '@/api/client'
import type { DishSummary } from '@/shared/types'

const maxRemembered = 5

// The last picks, newest first, so pressing again gives another dish (D-85). Shared by the home screen and the dish
// list, and only in memory. `who`: another person who logs in starts without them.
let recent: { who: string | null; ids: string[] } = { who: null, ids: [] }

/** "اختارلي": the server picks. `filters` are the ones of the dish list; `showing` is a dish already on the screen. */
export async function pickDish(who: string | null, filters?: URLSearchParams, showing?: string): Promise<DishSummary> {
  const picked = recent.who === who ? recent.ids : []
  const query = new URLSearchParams(filters)
  for (const id of new Set(showing ? [showing, ...picked] : picked)) query.append('skip', id)

  const dish = await api<DishSummary>(`/api/dishes/pick?${query}`)
  recent = { who, ids: [dish.id, ...picked.filter((id) => id !== dish.id)].slice(0, maxRemembered) }
  return dish
}
