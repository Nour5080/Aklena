import { listLink } from '@/dishes/listLink'
import type { PartyCartItem } from '@/shared/types'
import { picksIn } from './partyPick'

const dish = (dishId: string, count: number, addedByMe: boolean): PartyCartItem =>
  ({ dishId, nameAr: dishId, imageUrl: null, count, addedBy: [], addedByMe })

test('picksIn: what I picked, and how many people want each dish', () => {
  const { mine, counts } = picksIn([dish('a', 3, true), dish('b', 1, false)])
  expect([mine.has('a'), mine.has('b'), mine.has('c')]).toEqual([true, false, false])
  expect([counts.get('a'), counts.get('b'), counts.get('c')]).toEqual([3, 1, undefined])
})

test('a link to the list stays inside the party', () => {
  expect(String(listLink({ cuisineId: 4 }, 'the-code'))).toMatch(/^\/party\/the-code\/dishes\?at=\d+&cuisineId=4$/)
  expect(String(listLink({ cuisineId: 4 }))).toMatch(/^\/dishes\?at=\d+&cuisineId=4$/)
})
