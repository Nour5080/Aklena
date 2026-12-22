import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { api, errorMessage } from './api/client'
import { useAuth } from './auth/AuthContext'
import { readUserId } from './auth/session'
import { FridgeContext } from './fridgeContext'
import { deleteSharedFridge, loadFridge, maxFridgeItems, saveFridge } from './fridge'

/** A logged-in person's fridge. `who` says whose it is, so it is never shown to anyone else. */
type Account = { who: string; ids: number[]; error?: string; /** Loading failed, so we do not know what is in it. */ failed?: boolean }

const fullMessage = 'التلاجة فيها 50 مكوّن. شيل حاجة الأول.'

/**
 * A visitor's fridge lives in this tab (D-83). A logged-in person's lives in the account (D-82): logging in
 * empties the visitor's one without copying it, so whoever comes after the logout starts with an empty fridge.
 */
export function FridgeProvider({ children }: { children: ReactNode }) {
  const { userId } = useAuth()
  const [visitorIds, setVisitorIds] = useState(loadFridge)
  const [account, setAccount] = useState<Account>()
  const [version, setVersion] = useState(0)
  // Another person: the visitor's ids go during this render, so they never reach the screen.
  const [person, setPerson] = useState(userId)
  if (person !== userId) {
    setPerson(userId)
    setVisitorIds([])
  }
  // Saves wait for each other, so they reach the server in the order of the clicks.
  const queue = useRef<Promise<void>>(Promise.resolve())
  const waiting = useRef(0) // how many saves are in the line
  // A save failed, so the list on the screen may be wrong: load the real one when the line is empty.
  const stale = useRef(false)

  // Only an answer that is marked with the current person counts. Another person's state is simply not used,
  // so it is never shown, not even for one render.
  const mine = userId !== null && account?.who === userId ? account : undefined

  useEffect(deleteSharedFridge, [])

  useEffect(() => {
    if (userId === null) return
    saveFridge([])
    // If the person changes before the answer arrives, the old request is cancelled.
    const controller = new AbortController()
    api<number[]>('/api/me/fridge', { signal: controller.signal })
      .then((ids) => setAccount({ who: userId, ids }))
      .catch((error) => {
        if (!controller.signal.aborted) setAccount({ who: userId, ids: [], error: errorMessage(error), failed: true })
      })
    return () => controller.abort()
  }, [userId, version])

  /** Loads the real list after a failed save. The error stays on the screen. */
  const loadAgain = useCallback(async (who: string) => {
    try {
      const ids = await api<number[]>('/api/me/fridge')
      // Something was added or removed meanwhile, so this list is old already: the last save loads it again.
      if (waiting.current > 1) stale.current = true
      else if (readUserId() === who) setAccount((old) => ({ who, ids, error: old?.who === who ? old.error : undefined }))
    } catch {
      // the first error is the one to show
    }
  }, [])

  /** Puts one request in the line. It is dropped when another person is logged in by the time it is its turn. */
  function send(who: string, request: () => Promise<void>) {
    waiting.current++
    queue.current = queue.current.then(async () => {
      try {
        if (readUserId() !== who) return
        try {
          await request()
        } catch (error) {
          if (readUserId() !== who) return
          stale.current = true
          const text = errorMessage(error, { 400: fullMessage })
          setAccount((old) => (old?.who === who ? { ...old, error: text } : old))
        }
        // Only the last one in the line loads: before that, the list would miss what is still waiting.
        if (stale.current && waiting.current === 1 && readUserId() === who) {
          stale.current = false
          await loadAgain(who)
        }
      } finally {
        waiting.current--
      }
    })
  }

  /** `edit` gets the newest ids, not the ones on the screen: two quick clicks must not undo each other. */
  function change(edit: (ids: number[]) => number[], request: () => Promise<void>) {
    if (userId === null) {
      const next = edit(loadFridge())
      saveFridge(next)
      setVisitorIds(next)
      return
    }
    if (!mine || mine.failed) return
    setAccount((old) => (old?.who === userId ? { who: userId, ids: edit(old.ids) } : old))
    send(userId, request)
  }

  const ids = userId === null ? visitorIds : (mine?.ids ?? [])

  const value = {
    ids,
    ready: userId === null || mine !== undefined,
    error: mine?.error,
    failed: mine?.failed ?? false,
    add(id: number) {
      if (ids.includes(id) || ids.length >= maxFridgeItems) return
      change((old) => (old.includes(id) ? old : [...old, id]), () => api<void>(`/api/me/fridge/${id}`, { method: 'PUT' }))
    },
    remove(id: number) {
      change((old) => old.filter((x) => x !== id), () => api<void>(`/api/me/fridge/${id}`, { method: 'DELETE' }))
    },
    clear() {
      change(() => [], () => api<void>('/api/me/fridge', { method: 'DELETE' }))
    },
    reload() {
      if (userId === null) return
      setAccount(undefined)
      setVersion((v) => v + 1)
    },
  }

  return <FridgeContext value={value}>{children}</FridgeContext>
}
