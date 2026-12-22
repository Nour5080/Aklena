// Copied from client/src/youtube.ts: change both.
/**
 * Takes the video id out of a YouTube link, or null if the link is not a video.
 * Only the id goes into the player address, never the link itself.
 */
export function youtubeId(url: string): string | null {
  let link: URL
  try {
    link = new URL(url)
  } catch {
    return null
  }

  const [first, second] = link.pathname.split('/').filter(Boolean)
  const id =
    link.hostname === 'youtu.be' ? first
    : first === 'watch' ? link.searchParams.get('v')
    : first === 'shorts' || first === 'embed' ? second
    : null

  return id && /^[\w-]{11}$/.test(id) ? id : null
}
