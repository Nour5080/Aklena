// "What I have in the fridge" (D-49, D-82): main ingredient ids. A visitor's fridge is kept for this tab only,
// so the next guest on the device starts empty (D-83); a logged-in person's is kept in the account (FridgeProvider).
// Only the provider reads and writes it here.

import type { DishIngredient } from './api/types'

const storageKey = 'aklena.fridge'

/** The server accepts at most 50 ids. */
export const maxFridgeItems = 50

/** The saved ids, or an empty list when nothing (or something broken) is saved. */
export function loadFridge(): number[] {
  try {
    const value: unknown = JSON.parse(sessionStorage.getItem(storageKey) ?? '[]')
    return Array.isArray(value) ? cleanIds(value) : []
  } catch {
    return []
  }
}

export function saveFridge(ids: number[]): void {
  sessionStorage.setItem(storageKey, JSON.stringify(cleanIds(ids)))
}

/** Until D-83 everyone on this browser shared one saved fridge. Nobody knows whose it is, so it is deleted. */
export function deleteSharedFridge(): void {
  localStorage.removeItem(storageKey)
}

/** `have` for the API: "1,2,3". */
export function toHave(ids: number[]): string {
  return cleanIds(ids).join(',')
}

/** Positive whole numbers, no repeats, at most 50. */
function cleanIds(values: unknown[]): number[] {
  const ids = values.filter((v): v is number => typeof v === 'number' && Number.isInteger(v) && v > 0)
  return [...new Set(ids)].slice(0, maxFridgeItems)
}

export type Need = DishIngredient & { have: boolean }

/** What a dish needs beyond the basics (salt, water…), one line per main ingredient, marked with what is at home. */
export function needsOf(ingredients: DishIngredient[], fridge: number[]): Need[] {
  const seen = new Set<number>()
  return ingredients.flatMap((i) => {
    if (i.isStaple || seen.has(i.mainId)) return []
    seen.add(i.mainId)
    return [{ ...i, have: fridge.includes(i.mainId) || fridge.includes(i.id) }]
  })
}
