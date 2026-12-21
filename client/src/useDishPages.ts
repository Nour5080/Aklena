import { useCallback, useEffect, useLayoutEffect, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { api } from './api/client'
import type { DishSummary, PagedResult } from './api/types'

const pageSize = 9

type Pages = {
  /** Whose list it is, where in the browser's history, and with which filters. */
  key: string
  items: DishSummary[]
  /** How many pages are loaded; 0 before the first answer. */
  page: number
  total: number
  error?: unknown
}

// The last list and its scroll position, so Back from a dish shows the same place (D-84).
// It is only in memory: a refresh starts again from the first page.
let last: { pages: Pages; scroll: number } | undefined

function keepPages(pages: Pages) {
  last = { pages, scroll: last?.pages.key === pages.key ? last.scroll : 0 }
}

function keepScroll() {
  if (last) last.scroll = window.scrollY
}

/**
 * The dish list, one page after the other. `more` asks for the next page and adds it to the end.
 * `userId` is part of the key: the order is personal, so another person never gets this one's list.
 */
export function useDishPages(query: string, userId: string | null) {
  const { key: historyEntry } = useLocation()
  const key = `${userId ?? 'visitor'}|${historyEntry}|${query}`
  const start = (): Pages => (last?.pages.key === key ? last.pages : { key, items: [], page: 0, total: 0 })

  const [state, setState] = useState(start)
  // Other filters: the old list does not count any more.
  if (state.key !== key) setState(start())
  const [wanted, setWanted] = useState({ key, page: 1 })
  const wantedPage = wanted.key === key ? wanted.page : 1
  const failed = state.error !== undefined

  const loadedPage = state.page
  useEffect(() => {
    if (failed || loadedPage >= wantedPage) return
    const controller = new AbortController()
    const params = new URLSearchParams(query)
    params.set('page', String(wantedPage))
    params.set('pageSize', String(pageSize))
    api<PagedResult<DishSummary>>(`/api/dishes?${params}`, { signal: controller.signal })
      .then((answer) => setState((old) => (old.key === key ? add(old, answer, wantedPage) : old)))
      .catch((error) => {
        if (!controller.signal.aborted) setState((old) => (old.key === key ? { ...old, error } : old))
      })
    return () => controller.abort()
  }, [key, query, wantedPage, loadedPage, failed])

  useEffect(() => keepPages(state), [state])

  // Before the browser paints, so the list does not jump. The cleanup runs while the list is still on the page.
  useLayoutEffect(() => {
    if (last?.pages.key === key && last.scroll > 0) window.scrollTo(0, last.scroll)
    return keepScroll
  }, [key])

  const more = useCallback(() => setWanted({ key, page: loadedPage + 1 }), [key, loadedPage])
  const retry = () => setState((old) => ({ ...old, error: undefined }))

  return {
    items: state.items,
    total: state.total,
    error: state.error,
    /** False until the first page is here. */
    started: loadedPage > 0,
    hasMore: loadedPage > 0 && loadedPage * pageSize < state.total,
    more,
    retry,
  }
}

function add(old: Pages, answer: PagedResult<DishSummary>, page: number): Pages {
  // The order can change between two requests (a like in another tab), so a dish may come twice.
  const known = new Set(old.items.map((d) => d.id))
  return {
    key: old.key,
    items: [...old.items, ...answer.items.filter((d) => !known.has(d.id))],
    page,
    total: answer.totalCount,
  }
}
