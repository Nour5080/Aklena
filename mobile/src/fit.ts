/**
 * The letter size that makes a dish name fill `width`, as client/src/fit.ts does on the web.
 * A long name with spaces may take two lines, so its longest line counts, not all of it.
 */
export function nameSize(name: string, width: number): number {
  const words = name.trim().split(/\s+/)
  const longestWord = Math.max(...words.map((w) => w.length))
  const length = words.length > 1 && name.length > 8 ? Math.max(longestWord, Math.ceil(name.length / 2) + 1) : name.length
  return Math.min(110, width / (Math.max(length, 4) * 0.5))
}
