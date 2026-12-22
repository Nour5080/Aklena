import { useEffect, useState } from 'react'
import { api } from '@/api/client'
import type { DishSummary, PagedResult } from '@/shared/types'
import { addPage, failPage, hasMore, noPages, pageSize, pagesFor, refreshFailed } from './pages'

/**
 * The dish list, one page after the other. `more` asks for the next page and adds it to the end; `refresh` starts
 * again from the first page, and the old list stays on the screen until the new one is here.
 * `userId` is part of the key: the order is personal, so another person never gets this one's list.
 */
export function useDishPages(query: string, userId: string | null) {
  const key = `${userId ?? 'visitor'}|${query}`
  const [state, setState] = useState(() => noPages(key))
  const pages = pagesFor(state, key)
  // Other filters, or another person: the old list does not count any more.
  if (pages !== state) setState(pages)

  // The page that is on its way, or null. A new object starts a new request.
  const [asked, setAsked] = useState<{ key: string; page: number } | null>(null)
  const wanted = asked?.key === key ? asked : null
  const firstTime = pages.page === 0 && pages.failed === undefined
  if (firstTime && !wanted) setAsked({ key, page: 1 })

  useEffect(() => {
    if (!wanted) return
    const controller = new AbortController()
    const params = new URLSearchParams(query)
    params.set('page', String(wanted.page))
    params.set('pageSize', String(pageSize))
    api<PagedResult<DishSummary>>(`/api/dishes?${params}`, { signal: controller.signal })
      .then((answer) => (old: typeof state) => addPage(old, answer, wanted.page))
      .catch((error: unknown) => (old: typeof state) => failPage(old, wanted.page, error))
      .then((change) => {
        if (controller.signal.aborted) return
        setState((old) => (old.key === key ? change(old) : old))
        setAsked(null)
      })
    return () => controller.abort()
  }, [key, query, wanted])

  function ask(page: number) {
    setState((old) => ({ ...old, failed: undefined }))
    setAsked({ key, page })
  }

  const ofRefresh = refreshFailed(pages)

  return {
    items: pages.items,
    total: pages.total,
    /** Of the first load or the next page. */
    error: ofRefresh ? undefined : pages.failed?.error,
    /** Of a pull down: the old list is still there. */
    refreshError: ofRefresh ? pages.failed?.error : undefined,
    /** False until the first page is here. */
    started: pages.page > 0,
    refreshing: pages.page > 0 && wanted?.page === 1,
    hasMore: hasMore(pages),
    /** The next page. Does nothing while a request is on its way, or after a failed next page: that waits for `retry`. */
    more: () => {
      if (!wanted && (!pages.failed || ofRefresh) && hasMore(pages)) ask(pages.page + 1)
    },
    refresh: () => ask(1),
    retry: () => ask(pages.failed?.page ?? pages.page + 1),
  }
}
