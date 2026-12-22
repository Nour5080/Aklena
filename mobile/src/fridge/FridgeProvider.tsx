import { useEffect, useState, useSyncExternalStore, type ReactNode } from 'react'
import { useAuth } from '@/auth/AuthContext'
import { FridgeContext } from './fridgeContext'
import { createFridge, emptyFridge } from './store'

/** Gives every screen the fridge of whoever is logged in now. The rules are in `store.ts`. */
export function FridgeProvider({ children }: { children: ReactNode }) {
  const { userId } = useAuth()
  const [store] = useState(createFridge)
  const saved = useSyncExternalStore(store.onChange, store.get)
  useEffect(() => store.open(userId), [store, userId])

  // Right after a login or a logout the store still holds the last person's fridge: never show it, not even once.
  const { ids, ready, failed, error } = saved.who === userId ? saved : emptyFridge(userId)
  const { add, remove, clear, reload, refresh } = store
  return <FridgeContext value={{ ids, ready, failed, error, add, remove, clear, reload, refresh }}>{children}</FridgeContext>
}
