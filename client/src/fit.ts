import type { CSSProperties } from 'react'

/**
 * How many characters wide a dish name is, for CSS to size the huge names (`--len`).
 * A long name with spaces may take two lines, so its longest line counts, not all of it.
 */
export function nameFit(name: string): CSSProperties {
  const words = name.trim().split(/\s+/)
  const longestWord = Math.max(...words.map((w) => w.length))
  const length = words.length > 1 && name.length > 8 ? Math.max(longestWord, Math.ceil(name.length / 2) + 1) : name.length
  return { '--len': Math.max(length, 4) } as CSSProperties
}
