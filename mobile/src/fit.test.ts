import { nameSize } from './fit'

test('a long name gets smaller letters than a short one', () =>
  expect(nameSize('صينية سمك فيليه بالصوص الأبيض', 380)).toBeLessThan(nameSize('كشري', 380)))
test('a short name does not grow without end', () => expect(nameSize('رز', 380)).toBe(110))
test('the longest word has to fit in one line', () =>
  expect(nameSize('رز بالمستكاوالقرفة', 380)).toBeLessThanOrEqual(380 / (14 * 0.5)))
