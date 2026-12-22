/**
 * The numbers behind the tray. `turn` counts steps and never wraps around, so the tray keeps turning the same way
 * past the last dish. One step more turns it to the right on the screen: the plate at the left comes to the top.
 */

/** The remainder that stays positive: -1 of 5 is 4. */
export const wrap = (n: number, size: number) => ((n % size) + size) % size

/** After "اختارلي": one full turn, then on to the dish that was picked. */
export function placeOnWheel<T extends { id: string }>(dishes: T[], pick: T, turn: number): { dishes: T[]; turn: number } {
  const size = dishes.length
  let index = dishes.findIndex((d) => d.id === pick.id)
  let next = dishes
  if (index < 0) {
    // Not on the tray: it takes the place furthest from the top, where the change is not seen.
    index = wrap(turn + Math.floor(size / 2), size)
    next = dishes.map((d, i) => (i === index ? pick : d))
  }
  return { dishes: next, turn: turn + size + wrap(index - turn, size) }
}

/** The turn that brings a plate to the top the shorter way around. */
export function shortWay(turn: number, index: number, size: number): number {
  const ahead = wrap(index - turn, size)
  return turn + (ahead > size / 2 ? ahead - size : ahead)
}

const glide = 150 // milliseconds that the tray would go on moving when the finger leaves it

/** Where the tray stops after a swipe. `dx` and `speed` (per millisecond) are of the finger, `stepWidth` is one step. */
export const swipeTo = (from: number, dx: number, speed: number, stepWidth: number): number =>
  Math.round(from + (dx + speed * glide) / stepWidth)
