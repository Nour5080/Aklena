// Copied from client/src/fridge.ts: change both.
// Only the part that does not touch the browser's storage.

import type { DishIngredient } from './types'

/** The server accepts at most 50 ids. */
export const maxFridgeItems = 50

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
