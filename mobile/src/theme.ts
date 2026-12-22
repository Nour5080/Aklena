import type { TextStyle } from 'react-native'

/** The colors of client/src/styles/base.css: change both. */
export const colors = {
  paper: '#eef3f8',
  enamel: '#ffffff',
  rim: '#1d4e9e',
  rimDark: '#163d7d',
  ink: '#14233d',
  inkSoft: '#52617a',
  line: '#cbd6e4',
  field: '#8295ae',
  tomato: '#c93224',
  tomatoDark: '#a82618',
  tomatoPale: '#fdecea',
  sky: '#dfe9f8',
  gingham: '#dfe8f4',
  shade: 'rgba(20, 35, 61, 0.62)',
}

/**
 * No `lineHeight`: Android makes big numbers grow less than small ones, so with a large font the line gets too low
 * and the dots of a last ي are cut. Without it, the line takes the height the font asks for.
 */
export const type = {
  body: { fontFamily: 'IBMPlexSansArabic', fontWeight: '400', fontSize: 16, color: colors.ink },
  strong: { fontFamily: 'IBMPlexSansArabic', fontWeight: '600', fontSize: 16, color: colors.ink },
  hint: { fontFamily: 'IBMPlexSansArabic', fontWeight: '400', fontSize: 15, color: colors.inkSoft },
  h1: { fontFamily: 'Lalezar', fontSize: 38, color: colors.ink },
  h2: { fontFamily: 'Lalezar', fontSize: 30, color: colors.ink },
  h3: { fontFamily: 'Lalezar', fontSize: 24, color: colors.ink },
} satisfies Record<string, TextStyle>

/** The smallest height of anything that is touched. */
export const touch = 48
