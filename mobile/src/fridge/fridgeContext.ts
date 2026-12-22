import { createContext, useContext } from 'react'
import type { createFridge, Fridge } from './store'

export type FridgeInfo = Omit<Fridge, 'who'> &
  Pick<ReturnType<typeof createFridge>, 'add' | 'remove' | 'clear' | 'reload' | 'refresh'>

export const FridgeContext = createContext<FridgeInfo | null>(null)

export function useFridge(): FridgeInfo {
  const fridge = useContext(FridgeContext)
  if (!fridge) throw new Error('useFridge must be used inside FridgeProvider.')
  return fridge
}
