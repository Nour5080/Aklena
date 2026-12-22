import type { PartyCartItem, PartyParticipant } from '@/shared/types'

// The layouts of client/src/components/PartyTray.tsx: where plates sit, for 1 to 6 dishes. [right, down] from the
// middle and the plate's size, all as a share of the tray's width.
const layouts: { size: number; spots: [number, number][] }[] = [
  { size: 0.6, spots: [[0, 0]] },
  { size: 0.44, spots: [[-0.21, -0.08], [0.21, 0.08]] },
  { size: 0.41, spots: [[-0.17, -0.15], [0.21, -0.04], [-0.13, 0.25]] },
  { size: 0.36, spots: [[-0.18, -0.18], [0.19, -0.17], [-0.19, 0.18], [0.18, 0.19]] },
  { size: 0.32, spots: [[-0.21, -0.18], [0.17, -0.23], [-0.25, 0.15], [0.06, 0.1], [0.29, 0.1]] },
  { size: 0.29, spots: [[-0.18, -0.24], [0.15, -0.24], [-0.29, 0.03], [0.01, 0.03], [0.3, 0.04], [-0.07, 0.3]] },
]
const maxSeats = 8

/** Most wanted first. */
export const byVotes = (cart: PartyCartItem[]) => [...cart].sort((a, b) => b.count - a.count)

/** The more people want a dish, the bigger its plate. Only six fit, and the selected one always has a place. */
export function platesOnTray(dishes: PartyCartItem[], selected: PartyCartItem | undefined) {
  let shown = dishes.slice(0, layouts.length)
  if (selected && !shown.includes(selected)) shown = [...shown.slice(0, -1), selected]
  const layout = layouts[Math.max(shown.length, 1) - 1]
  const most = Math.max(...shown.map((d) => d.count), 1)
  return shown.map((dish, index) => {
    const [right, down] = layout.spots[index]
    // One vote fewer makes the plate a little smaller, but never too small to touch.
    return { dish, right, down, size: layout.size * (0.78 + 0.22 * (dish.count / most)) }
  })
}

/** Names around the edge, with me at the top. `angle` goes around from there. A long list ends with "و3 كمان". */
export function seatsAround(participants: PartyParticipant[], myId: string, selected: PartyCartItem | undefined) {
  const people = [...participants].sort((a, b) => Number(b.id === myId) - Number(a.id === myId))
  const seated = people.length > maxSeats ? people.slice(0, maxSeats - 1) : people
  const seats = seated.map((p) => ({
    key: p.id,
    text: p.id === myId ? 'إنت' : p.name,
    isGuest: p.isGuest && p.id !== myId,
    wants: selected?.addedBy.includes(p.id) ?? false,
  }))
  const more = people.length - seated.length
  if (more > 0) seats.push({ key: 'more', text: `و${more} كمان`, isGuest: false, wants: false })
  return seats.map((seat, index) => ({ ...seat, angle: (index * 2 * Math.PI) / seats.length }))
}
