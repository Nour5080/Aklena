import { secondsLeft } from './undo'

const now = 1_000_000

test.each([[30, 30], [29.9, 30], [0.2, 1], [0, 0], [-5, 0]])('%s seconds before the deadline shows %s', (seconds, shown) =>
  expect(secondsLeft(now + seconds * 1000, now)).toBe(shown))
