import type { CSSProperties } from 'react'
import type { PartyCartItem, PartyParticipant } from '../api/types'
import tray from '../assets/tray.webp'
import { DishImage } from './DishImage'

// Where plates sit on the tray, for 1 to 6 dishes: [right, down] from the middle, and the plate's size.
// All in % of the tray's width.
const layouts: { size: number; spots: [number, number][] }[] = [
  { size: 60, spots: [[0, 0]] },
  { size: 44, spots: [[-21, -8], [21, 8]] },
  { size: 41, spots: [[-17, -15], [21, -4], [-13, 25]] },
  { size: 36, spots: [[-18, -18], [19, -17], [-19, 18], [18, 19]] },
  { size: 32, spots: [[-21, -18], [17, -23], [-25, 15], [6, 10], [29, 10]] },
  { size: 29, spots: [[-18, -24], [15, -24], [-29, 3], [1, 3], [30, 4], [-7, 30]] },
]
const maxSeats = 8

type Props = {
  /** Most wanted first. */
  dishes: PartyCartItem[]
  selected: PartyCartItem | undefined
  participants: PartyParticipant[]
  myId: string
  onSelect: (dishId: string) => void
}

/** The party at a glance: the more people want a dish, the bigger its plate; names turn red on their choice. */
export function PartyTray({ dishes, selected, participants, myId, onSelect }: Props) {
  // Only six plates fit. The selected one always has a place; the list beside the tray has them all.
  let shown = dishes.slice(0, layouts.length)
  if (selected && !shown.includes(selected)) shown = [...shown.slice(0, -1), selected]
  const layout = layouts[Math.max(shown.length, 1) - 1]
  const most = Math.max(...shown.map((d) => d.count), 1)

  // Names go around the edge, with me at the top. A long list ends with "و3 كمان".
  const people = participants.toSorted((a, b) => Number(b.id === myId) - Number(a.id === myId))
  const crowded = people.length > maxSeats
  const seated = crowded ? people.slice(0, maxSeats - 1) : people
  const seats = seated.map((p) => ({
    key: p.id,
    text: p.id === myId ? 'إنت' : p.name,
    isGuest: p.isGuest && p.id !== myId,
    wants: selected?.addedBy.includes(p.id) ?? false,
  }))
  if (crowded) seats.push({ key: 'more', text: `و${people.length - seated.length} كمان`, isGuest: false, wants: false })

  return (
    <div className="party-tray">
      <img src={tray} alt="" />
      {shown.map((dish, index) => {
        const [right, down] = layout.spots[index]
        // One vote fewer makes the plate a little smaller, but never too small to press.
        const size = layout.size * (0.78 + 0.22 * (dish.count / most))
        return (
          <button
            key={dish.dishId} type="button" className="bare party-plate" aria-pressed={dish === selected}
            style={{ left: `${50 + right}%`, top: `${50 + down}%`, width: `${size}%` }}
            aria-label={`${dish.nameAr}، ${dish.count} عايزينه`}
            onClick={() => onSelect(dish.dishId)}
          >
            <DishImage url={dish.imageUrl} name={dish.nameAr} size="card" />
            <span className="party-votes">{dish.count}</span>
          </button>
        )
      })}
      <ul className="party-seats" aria-label={`اللي في اللمّة (${participants.length})`}>
        {seats.map((seat, index) => (
          <li
            key={seat.key} className={seat.wants ? 'wants' : undefined}
            style={{ '--seat': `${(index * 360) / seats.length}deg` } as CSSProperties}
          >
            <span>{seat.text}</span>
            {seat.isGuest && <small>ضيف</small>}
          </li>
        ))}
      </ul>
    </div>
  )
}
