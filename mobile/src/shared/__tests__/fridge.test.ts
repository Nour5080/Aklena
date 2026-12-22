import { needsOf, toHave } from '../fridge'
import type { DishIngredient } from '../types'

const line = (id: number, mainId = id, isStaple = false): DishIngredient =>
  ({ id, mainId, isStaple, name: `${id}`, nameIsArabic: true, quantity: null })

test('needsOf leaves out staples and repeats', () => {
  const needs = needsOf([line(1), line(2, 2, true), line(3, 1), line(4)], [])
  expect(needs.map((n) => n.id)).toEqual([1, 4])
})

test('needsOf marks what is at home, by the main ingredient too', () => {
  const needs = needsOf([line(1), line(3, 9), line(4)], [1, 9])
  expect(needs.map((n) => n.have)).toEqual([true, true, false])
})

test('toHave drops what the server would refuse', () =>
  expect(toHave([3, 3, -1, 0, 1.5, 7])).toBe('3,7'))

test('toHave sends at most 50 ids', () =>
  expect(toHave(Array.from({ length: 60 }, (_, i) => i + 1)).split(',')).toHaveLength(50))
