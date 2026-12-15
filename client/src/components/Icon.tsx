// Line icons drawn for the app; they take the color of the text around them.
const paths = {
  search: 'M18 11a7 7 0 1 1-14 0a7 7 0 0 1 14 0M20 20l-4-4',
  filter: 'M4 7h16M7 12h10M10 17h4',
  cart: 'M3 10h18l-2 9H5zM8 10l3-6M16 10l-3-6',
  menu: 'M4 7h16M4 12h16M4 17h16',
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
  up: 'M12 19V5M6 11l6-6 6 6',
  down: 'M12 5v14M6 13l6 6 6-6',
  undo: 'M8 5L4 9l4 4M4 9h10a5 5 0 0 1 0 10h-3',
}

/** Decoration only: the button or link around it must have text or an aria-label. */
export function Icon({ name, size = 20 }: { name: keyof typeof paths; size?: number }) {
  return (
    <svg
      className="icon" width={size} height={size} viewBox="0 0 24 24" aria-hidden="true"
      fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round"
    >
      <path d={paths[name]} />
    </svg>
  )
}
