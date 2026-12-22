import type { PartyCartItem, PartyParticipant } from '@/shared/types'
import { byVotes, platesOnTray, seatsAround } from './onTray'

const dish = (dishId: string, count: number, addedBy: string[] = []): PartyCartItem =>
  ({ dishId, nameAr: dishId, imageUrl: null, count, addedBy, addedByMe: false })
const person = (id: string, isGuest = false): PartyParticipant => ({ id, name: id, isGuest, isHost: false })

test('byVotes: the most wanted first, and the cart itself stays as it was', () => {
  const cart = [dish('a', 1), dish('b', 3), dish('c', 1)]
  expect(byVotes(cart).map((d) => d.dishId)).toEqual(['b', 'a', 'c'])
  expect(cart[0].dishId).toBe('a')
})

describe('platesOnTray', () => {
  test('one dish lies in the middle', () =>
    expect(platesOnTray([dish('a', 2)], undefined)).toEqual([{ dish: dish('a', 2), right: 0, down: 0, size: 0.6 }]))

  test('fewer votes: a smaller plate, but never a very small one', () => {
    const [most, least] = platesOnTray([dish('a', 20), dish('b', 1)], undefined)
    expect(most.size).toBeCloseTo(0.44)
    expect(least.size).toBeGreaterThan(0.44 * 0.78)
    expect(least.size).toBeLessThan(most.size)
  })

  test('six at most, and the selected one is always there', () => {
    const dishes = 'abcdefgh'.split('').map((id) => dish(id, 1))
    const ids = (selected?: PartyCartItem) => platesOnTray(dishes, selected).map((p) => p.dish.dishId).join('')
    expect(ids()).toBe('abcdef')
    expect(ids(dishes[1])).toBe('abcdef')
    expect(ids(dishes[7])).toBe('abcdeh')
  })

  test('an empty tray', () => expect(platesOnTray([], undefined)).toEqual([]))
})

describe('seatsAround', () => {
  test('I am at the top, guests are marked, and who wants the selected dish is too', () => {
    const seats = seatsAround([person('Omar'), person('Mona', true), person('me', true)], 'me', dish('a', 1, ['Mona']))
    expect(seats).toEqual([
      { key: 'me', text: 'إنت', isGuest: false, wants: false, angle: 0 },
      { key: 'Omar', text: 'Omar', isGuest: false, wants: false, angle: (2 * Math.PI) / 3 },
      { key: 'Mona', text: 'Mona', isGuest: true, wants: true, angle: (4 * Math.PI) / 3 },
    ])
  })

  test('eight names at most: the rest are counted in the last seat', () => {
    const people = (n: number) => Array.from({ length: n }, (_, i) => person(`p${i}`))
    expect(seatsAround(people(8), 'p0', undefined).map((s) => s.text)).toHaveLength(8)
    const seats = seatsAround(people(20), 'p0', undefined)
    expect(seats).toHaveLength(8)
    expect(seats[7].text).toBe('و13 كمان')
  })
})
