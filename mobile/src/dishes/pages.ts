import type { DishSummary, PagedResult } from '@/shared/types'

export const pageSize = 9

export type Pages = {
  /** Whose list it is, and with which filters. */
  key: string
  items: DishSummary[]
  /** How many pages are loaded; 0 before the first answer. */
  page: number
  total: number
  /** The request that failed last: which page, and why. */
  failed?: { page: number; error: unknown }
}

export const noPages = (key: string): Pages => ({ key, items: [], page: 0, total: 0 })

/** The order is personal, so a list only counts for the person and the filters it was loaded for. */
export const pagesFor = (pages: Pages, key: string): Pages => (pages.key === key ? pages : noPages(key))

/** Page 1 starts the list again; the others go to its end. */
export function addPage(old: Pages, answer: PagedResult<DishSummary>, page: number): Pages {
  const before = page === 1 ? [] : old.items
  // The order can change between two requests (a like, a new dish), so a dish may come twice.
  const known = new Set(before.map((d) => d.id))
  return {
    key: old.key,
    items: [...before, ...answer.items.filter((d) => !known.has(d.id))],
    page,
    total: answer.totalCount,
  }
}

export const failPage = (old: Pages, page: number, error: unknown): Pages => ({ ...old, failed: { page, error } })

/** Page 1 failed over a list that is already shown: a pull down, not the first load. */
export const refreshFailed = ({ page, failed }: Pages): boolean => page > 0 && failed?.page === 1

export const hasMore = ({ page, total }: Pages): boolean => page > 0 && page * pageSize < total
