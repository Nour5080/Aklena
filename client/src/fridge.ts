// "What I have in the fridge" (D-49): main ingredient ids kept in this browser only, no account needed.
// The browse page also puts them in the address (`have=1,2,3`) while the fridge filter is on.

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
