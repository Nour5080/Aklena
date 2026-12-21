import { createContext, useContext } from 'react'

export type FridgeInfo = {
  /** Main ingredient ids, oldest added first. */
  ids: number[]
  /** False while a logged-in person's fridge is still loading. A visitor's fridge is ready at once. */
  ready: boolean
  /** Arabic text when loading or saving failed. */
  error?: string
  /** Loading failed: `ids` is empty because we do not know them, and nothing can be changed. */
  failed: boolean
  add: (id: number) => void
  remove: (id: number) => void
  clear: () => void
  /** Loads the fridge again from the server. */
  reload: () => void
}

export const FridgeContext = createContext<FridgeInfo | null>(null)

export function useFridge(): FridgeInfo {
  const fridge = useContext(FridgeContext)
  if (!fridge) throw new Error('useFridge must be used inside FridgeProvider.')
  return fridge
}
