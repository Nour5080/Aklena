// "What I have in the fridge" (D-49, D-82): main ingredient ids. A visitor's fridge is kept in this browser;
// a logged-in person's fridge is kept in the account (FridgeProvider). Only the provider reads and writes it here.
// The dish list also puts them in the address (`have=1,2,3`) while the fridge filter is on.

import type { DishIngredient } from './api/types'

const storageKey = 'aklena.fridge'

/** The server accepts at most 50 ids. */
export const maxFridgeItems = 50

/** The saved ids, or an empty list when nothing (or something broken) is saved. */
export function loadFridge(): number[] {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(storageKey) ?? '[]')
    return Array.isArray(value) ? cleanIds(value) : []
  } catch {
    return []
  }
}

export function saveFridge(ids: number[]): void {
  localStorage.setItem(storageKey, JSON.stringify(cleanIds(ids)))
}

/** `have` for the address and the API: "1,2,3". */
export function toHave(ids: number[]): string {
  return cleanIds(ids).join(',')
}

/** Reads `have` from the address; bad parts are dropped instead of failing. */
export function fromHave(have: string | null): number[] {
  return cleanIds((have ?? '').split(',').map(Number))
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
