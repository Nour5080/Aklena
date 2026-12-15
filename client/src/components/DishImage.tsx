import { useState } from 'react'

/**
 * The dish photo served on an enamel plate (the plate itself is a CSS background).
 * Shows the first letter of the name when there is no photo or it fails to load.
 * The size comes from the CSS of the place it is used in.
 */
export function DishImage({ url, name }: { url: string | null | undefined; name: string }) {
  const [failedUrl, setFailedUrl] = useState<string | null>(null)
  const empty = !url || url === failedUrl

  return (
    <span className="plate" aria-hidden="true">
      {empty
        ? <span className="plate-letter">{name.trim().charAt(0)}</span>
        : <span className="plate-food"><img src={url} alt="" loading="lazy" onError={() => setFailedUrl(url)} /></span>}
    </span>
  )
}
