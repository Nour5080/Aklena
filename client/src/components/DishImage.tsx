import { useState } from 'react'

/** Shows the first letter of the name when there is no image or it fails to load. */
export function DishImage({ url, name }: { url: string | null; name: string }) {
  const [failedUrl, setFailedUrl] = useState<string | null>(null)

  if (!url || url === failedUrl) {
    return <div className="dish-image dish-image-empty" aria-hidden="true">{name.trim().charAt(0)}</div>
  }
  return <img className="dish-image" src={url} alt="" loading="lazy" onError={() => setFailedUrl(url)} />
}
