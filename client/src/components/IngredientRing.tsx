import type { Need } from '../fridge'
import { DishImage } from './DishImage'

const maxCharacters = 62 // more than this does not fit around the plate
const gap = 3 // characters of empty space after each name

/** Ingredient names written around the plate. Decoration: the full list is in text next to it. */
export function IngredientRing({ needs, url, name }: { needs: Need[]; url: string | null; name: string }) {
  // As many Arabic names as fit; each one gets a share of the circle by its length.
  const shown: Need[] = []
  let used = 0
  for (const need of needs) {
    const width = need.name.length + gap
    if (!need.nameIsArabic || used + width > maxCharacters) continue
    used += width
    shown.push(need)
  }
  if (shown.length < 3) return null

  // Where each name starts: the widths of the names before it.
  const starts = shown.map((_, index) => shown.slice(0, index).reduce((sum, n) => sum + n.name.length + gap, 0))

  return (
    <div className="ring" aria-hidden="true">
      <DishImage url={url} name={name} />
      {shown.map((need, index) => {
        // Degrees from the top, going left because Arabic reads from the right.
        const angle = ((starts[index] + (need.name.length + gap) / 2) / used) * 360
        // Names in the lower half are turned over, so they are never upside down.
        const turned = angle > 95 && angle < 265 ? 180 : 0
        return (
          <span
            key={need.mainId} className={need.have ? undefined : 'ring-missing'}
            style={{ transform: `translate(-50%, -50%) rotate(${-angle}deg) translateY(calc(var(--ring) * -0.5)) rotate(${turned}deg)` }}
          >
            {need.name}
          </span>
        )
      })}
    </div>
  )
}
