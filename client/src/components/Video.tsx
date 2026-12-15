import { useState } from 'react'
import { youtubeId } from '../youtube'
import { DishImage } from './DishImage'
import { Icon } from './Icon'

type Props = { url: string; imageUrl: string | null; dishName: string }

/** The dish on a plate with a play button. YouTube's player loads only after the click. */
export function Video({ url, imageUrl, dishName }: Props) {
  const [playing, setPlaying] = useState(false)
  const videoId = youtubeId(url)

  if (!videoId) return <a href={url} target="_blank" rel="noreferrer">افتح الفيديو على YouTube</a>
  if (!playing) {
    return (
      <button type="button" className="bare video video-cover" aria-label={`شغّل فيديو ${dishName}`} onClick={() => setPlaying(true)}>
        <DishImage url={imageUrl} name={dishName} />
        <span className="video-play"><Icon name="play" size={30} /></span>
      </button>
    )
  }
  return (
    <iframe
      className="video"
      src={`https://www.youtube-nocookie.com/embed/${videoId}?autoplay=1`}
      title={`فيديو تحضير ${dishName}`}
      allow="autoplay; encrypted-media; picture-in-picture"
      referrerPolicy="strict-origin-when-cross-origin"
      allowFullScreen
    />
  )
}
