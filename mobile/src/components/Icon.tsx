import Svg, { Path } from 'react-native-svg'

// The line icons of client/src/components/Icon.tsx, and four of our own for the tabs.
const paths = {
  home: 'M4 11l8-7 8 7M6 9.5V20h12V9.5M10 20v-6h4v6',
  dishes: 'M21 12a9 9 0 1 1-18 0a9 9 0 0 1 18 0M16 12a4 4 0 1 1-8 0a4 4 0 0 1 8 0',
  party: 'M12 8a3 3 0 1 1-6 0a3 3 0 0 1 6 0M3 20c0-4 2-6 6-6s6 2 6 6M15 5a3 3 0 0 1 0 6M17 14c3 0 4 2 4 6',
  account: 'M16 8a4 4 0 1 1-8 0a4 4 0 0 1 8 0M4 21c0-5 3-7 8-7s8 2 8 7',
  search: 'M18 11a7 7 0 1 1-14 0a7 7 0 0 1 14 0M20 20l-4-4',
  filter: 'M4 7h16M7 12h10M10 17h4',
  cart: 'M3 10h18l-2 9H5zM8 10l3-6M16 10l-3-6',
  like: 'M7 11v9H4v-9zM7 11l4-8c2 0 3 1 3 3l-1 4h6l-2 10H7',
  dislike: 'M7 13V4H4v9zM7 13l4 8c2 0 3-1 3-3l-1-4h6L17 4H7',
  close: 'M6 6l12 12M18 6L6 18',
  right: 'M9 5l7 7-7 7',
  left: 'M15 5l-7 7 7 7',
  link: 'M10 14a4 4 0 0 0 6 0l3-3a4 4 0 0 0-6-6l-1 1M14 10a4 4 0 0 0-6 0l-3 3a4 4 0 0 0 6 6l1-1',
  plus: 'M12 5v14M5 12h14',
  check: 'M5 12l5 5L19 7',
  play: 'M8 5l11 7-11 7z',
  fridge: 'M6 3h12v18H6zM6 10h12M9 6v2M9 13v3',
  undo: 'M8 5L4 9l4 4M4 9h10a5 5 0 0 1 0 10h-3',
}

export type IconName = keyof typeof paths

/** Decoration only: the button or tab around it must have text or an `accessibilityLabel`. */
export function Icon({ name, size = 20, color }: { name: IconName; size?: number; color: string }) {
  return (
    <Svg width={size} height={size} viewBox="0 0 24 24" fill="none" accessible={false} importantForAccessibility="no-hide-descendants">
      <Path d={paths[name]} stroke={color} strokeWidth={2} strokeLinecap="round" strokeLinejoin="round" />
    </Svg>
  )
}
