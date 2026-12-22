import type { DishSummary } from '@/shared/types'
import { addPage, failPage, hasMore, noPages, pagesFor, refreshFailed } from './pages'

const dish = (id: string) => ({ id, nameAr: id }) as DishSummary
const answer = (ids: string[], totalCount = 20) => ({ items: ids.map(dish), page: 1, pageSize: 9, totalCount })
const ids = (pages: { items: DishSummary[] }) => pages.items.map((d) => d.id)

const first = addPage(noPages('nour|'), answer(['a', 'b']), 1)

test('addPage puts the next page at the end', () => {
  const both = addPage(first, answer(['c', 'd']), 2)
  expect(ids(both)).toEqual(['a', 'b', 'c', 'd'])
  expect(both.page).toBe(2)
})

test('addPage drops a dish that came twice', () =>
  expect(ids(addPage(first, answer(['b', 'c']), 2))).toEqual(['a', 'b', 'c']))

test('page 1 again (pull down) replaces the list', () => {
  const both = addPage(first, answer(['c']), 2)
  const again = addPage(both, answer(['b', 'x'], 2), 1)
  expect(ids(again)).toEqual(['b', 'x'])
  expect([again.page, again.total]).toEqual([1, 2])
})

test('a failed refresh keeps the dishes', () => {
  const failed = failPage(first, 1, new Error('x'))
  expect(ids(failed)).toEqual(['a', 'b'])
  expect([failed.page, failed.total]).toEqual([1, 20])
  expect(failed.failed?.page).toBe(1)
  expect(refreshFailed(failed)).toBe(true)
})

test('a failed next page or first load is not a failed refresh', () => {
  expect(refreshFailed(failPage(first, 2, new Error('x')))).toBe(false)
  expect(refreshFailed(failPage(noPages('x'), 1, new Error('x')))).toBe(false)
  expect(refreshFailed(first)).toBe(false)
})

test('a good answer takes the old failure away', () =>
  expect(addPage(failPage(first, 2, new Error('x')), answer(['c']), 2).failed).toBeUndefined())

test('a different userId starts with an empty list', () => {
  expect(pagesFor(first, 'nour|')).toBe(first)
  expect(pagesFor(first, 'sara|')).toEqual(noPages('sara|'))
})

test('hasMore: only after the first answer, until every dish is here', () => {
  expect(hasMore(noPages('x'))).toBe(false)
  expect(hasMore(first)).toBe(true) // 1 page of 9 out of 20
  expect(hasMore({ ...first, page: 2 })).toBe(true)
  expect(hasMore({ ...first, page: 3 })).toBe(false)
})
