// Copied from client/src/photoSize.ts: change both.
/**
 * The link a photo is asked for with. `thumb.wikimedia.org` often does not answer, and `upload.wikimedia.org` has
 * the same files under the same paths (D-105). Any other link comes back as it is.
 */
export function fullPhoto(url: string): string {
  return url.replace(/^https:\/\/thumb\.wikimedia\.org\//i, 'https://upload.wikimedia.org/')
}

/**
 * The link of a smaller copy of a dish photo, for the places where the plate is small (D-92).
 * Each host makes the small copy itself; we only change the link. Any other link comes back as it is.
 * Every rule was checked on the photos we use: Flickr 400 px, Wikimedia 330 px, TheMealDB 350 px.
 */
export function cardPhoto(url: string): string {
  let link: URL
  try {
    link = new URL(fullPhoto(url))
  } catch {
    return url
  }

  const host = link.hostname
  const path = link.pathname

  // Flickr: the letter before ".jpg" is the size; the same secret works for "_w".
  if (host === 'live.staticflickr.com' && /_[bz]\.jpg$/.test(path)) {
    link.pathname = path.replace(/_[bz]\.jpg$/, '_w.jpg')
    return link.toString()
  }

  if (host === 'upload.wikimedia.org') {
    // A thumb: /thumb/a/ab/File.jpg/960px-File.jpg → 330px. A thumb already that small stays.
    const thumb = /^(\/wikipedia\/commons\/thumb\/.+\/)(\d+)px-([^/]+)$/.exec(path)
    if (thumb) {
      if (Number(thumb[2]) <= 330) return link.toString()
      link.pathname = `${thumb[1]}330px-${thumb[3]}`
      return link.toString()
    }
    // An original: /a/ab/File.jpg → /thumb/a/ab/File.jpg/330px-File.jpg (photos only).
    const original = /^\/wikipedia\/commons\/(\w\/\w\w)\/([^/]+\.(?:jpe?g|png))$/i.exec(path)
    if (original) {
      link.pathname = `/wikipedia/commons/thumb/${original[1]}/${original[2]}/330px-${original[2]}`
      return link.toString()
    }
    return link.toString()
  }

  // TheMealDB: "/medium" after the file name.
  if (host === 'www.themealdb.com' && /^\/images\/media\/meals\/[^/]+\.(?:jpe?g|png)$/i.test(path)) {
    link.pathname = `${path}/medium`
    return link.toString()
  }

  return url
}
