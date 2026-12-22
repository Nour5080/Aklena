import { useState } from 'react'
import { cardPhoto, fullPhoto } from '../photoSize'

/**
 * The dish photo served on an enamel plate (the plate itself is a CSS background).
 * Shows the first letter of the name when there is no photo or it fails to load.
 * The size comes from the CSS of the place it is used in.
 * size="card": a small plate, so a smaller copy of the photo is asked for (D-92); if it fails, the full one.
 * first: the main photo of the page, so it loads at once instead of waiting its turn.
 */
export function DishImage({ url, name, size = 'full', first = false }: {
  url: string | null | undefined
  name: string
  size?: 'full' | 'card'
  first?: boolean
}) {
  // The links that failed to load, so the next one is tried and the same one is never asked for again.
  const [failed, setFailed] = useState<string[]>([])
  const tries = url ? [...new Set(size === 'card' ? [cardPhoto(url), fullPhoto(url)] : [fullPhoto(url)])] : []
  const src = tries.find((link) => !failed.includes(link))

  return (
    <span className="plate" aria-hidden="true">
      {!src
        ? <span className="plate-letter">{name.trim().charAt(0)}</span>
        : (
          <span className="plate-food">
            <img
              src={src} alt="" decoding="async"
              loading={first ? 'eager' : 'lazy'} fetchPriority={first ? 'high' : undefined}
              onError={() => setFailed((list) => [...list, src])}
            />
          </span>
        )}
    </span>
  )
}
