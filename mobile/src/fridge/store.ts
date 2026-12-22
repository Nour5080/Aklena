import { api } from '@/api/client'
import { readUserId } from '@/auth/session'
import { errorMessage } from '@/shared/errors'
import { maxFridgeItems } from '@/shared/fridge'

export type Fridge = {
  /** Whose it is; null for a visitor. */
  who: string | null
  /** Main ingredient ids, oldest added first. */
  ids: number[]
  /** False while a logged-in person's fridge is still loading. A visitor's fridge is ready at once. */
  ready: boolean
  /** Loading failed: `ids` is empty because we do not know them, and nothing can be changed. */
  failed: boolean
  /** Arabic text when loading or saving failed. */
  error?: string
}

export const emptyFridge = (who: string | null): Fridge => ({ who, ids: [], ready: who === null, failed: false })

const fullMessage = 'التلاجة فيها 50 مكوّن. شيل حاجة الأول.'

/**
 * What is in the fridge, without React, so that it can be tested alone. A visitor's is only in memory (D-83).
 * A logged-in person's is in the account (D-82); logging in empties the visitor's one without copying it.
 */
export function createFridge() {
  let fridge = emptyFridge(null)
  const listeners = new Set<() => void>()
  let loads = 0

  // Saves wait for each other, so they reach the server in the order of the taps.
  let line: Promise<void> = Promise.resolve()
  let waiting = 0
  // The list on the screen may be wrong: load the real one when nothing is left in the line.
  let stale = false

  function set(next: Fridge) {
    fridge = next
    listeners.forEach((listener) => listener())
  }

  const isHere = (who: string | null) => fridge.who === who && readUserId() === who

  /** Puts one piece of work in the line. It is dropped when another person is here by the time it is its turn. */
  function send(who: string, work: () => Promise<void>) {
    waiting++
    line = line.then(async () => {
      if (isHere(who)) await work()
      waiting--
      loadIfStale(who)
    })
  }

  function loadIfStale(who: string) {
    if (!stale || waiting > 0) return
    stale = false
    send(who, async () => {
      try {
        const ids = await api<number[]>('/api/me/fridge')
        if (waiting > 1) stale = true // changed meanwhile, so this list is old already
        else if (isHere(who)) set({ ...fridge, ids })
      } catch {
        // The list that is on the screen stays. After a failed save, its error is the one to show.
      }
    })
  }

  function load(who: string) {
    const mine = ++loads
    const show = (result: Partial<Fridge>) => {
      if (mine === loads && isHere(who)) set({ ...emptyFridge(who), ready: true, ...result })
    }
    api<number[]>('/api/me/fridge').then(
      (ids) => show({ ids }),
      (error: unknown) => show({ failed: true, error: errorMessage(error) }),
    )
  }

  function change(edit: (ids: number[]) => number[], path: string, method: 'PUT' | 'DELETE') {
    const { who, ready, failed } = fridge
    if (!isHere(who) || !ready || failed) return
    set({ ...fridge, ids: edit(fridge.ids) })
    if (who === null) return
    send(who, async () => {
      try {
        await api<void>(path, { method })
      } catch (error) {
        if (!isHere(who)) return
        stale = true
        set({ ...fridge, error: errorMessage(error, { 400: fullMessage }) })
      }
    })
  }

  return {
    get: () => fridge,
    /** Calls `listener` after every change, until the returned function is called. */
    onChange(listener: () => void) {
      listeners.add(listener)
      return () => { listeners.delete(listener) }
    },
    /** Another person is here, or nobody: starts with nothing of the one before. */
    open(who: string | null) {
      if (fridge.who === who) return
      stale = false
      set(emptyFridge(who))
      if (who !== null) load(who)
    },
    add(id: number) {
      if (fridge.ids.includes(id) || fridge.ids.length >= maxFridgeItems) return
      change((ids) => [...ids, id], `/api/me/fridge/${id}`, 'PUT')
    },
    remove: (id: number) => change((ids) => ids.filter((x) => x !== id), `/api/me/fridge/${id}`, 'DELETE'),
    clear: () => change(() => [], '/api/me/fridge', 'DELETE'),
    /** Loads the fridge again after an error. */
    reload() {
      const { who } = fridge
      if (who === null) return
      set(emptyFridge(who))
      load(who)
    },
    /** Asks quietly if something changed on another device. The list stays on the screen meanwhile. */
    refresh() {
      const { who, ready, failed } = fridge
      if (who === null || !ready || failed) return
      stale = true
      loadIfStale(who)
    },
  }
}
