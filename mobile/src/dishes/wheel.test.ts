import { placeOnWheel, shortWay, swipeTo, wrap } from './wheel'

const dish = (id: string) => ({ id })
const five = ['a', 'b', 'c', 'd', 'e'].map(dish)

test('wrap stays positive', () => expect([wrap(-1, 5), wrap(5, 5), wrap(12, 5)]).toEqual([4, 0, 2]))

describe('placeOnWheel', () => {
  test('a dish that is there: one full turn and then on to it', () => {
    const next = placeOnWheel(five, dish('c'), 0)
    expect(next).toEqual({ dishes: five, turn: 7 })
    expect(next.dishes[wrap(next.turn, 5)]).toEqual(dish('c'))
  })

  test('from a turn below zero it also ends on the dish', () =>
    expect(placeOnWheel(five, dish('b'), -3).turn).toBe(6))

  test('a new dish takes the place furthest from the top', () => {
    const next = placeOnWheel(five, dish('new'), 1)
    expect(next.dishes.map((d) => d.id)).toEqual(['a', 'b', 'c', 'new', 'e'])
    expect(next.dishes[wrap(next.turn, 5)]).toEqual(dish('new'))
  })

  test('2 dishes: the new one is not put in the place on the screen', () => {
    const next = placeOnWheel([dish('a'), dish('b')], dish('new'), 0)
    expect(next).toEqual({ dishes: [dish('a'), dish('new')], turn: 3 })
  })

  test('1 dish: the tray turns once around, with the new dish or the same one', () => {
    expect(placeOnWheel([dish('a')], dish('new'), 4)).toEqual({ dishes: [dish('new')], turn: 5 })
    expect(placeOnWheel([dish('a')], dish('a'), 4)).toEqual({ dishes: [dish('a')], turn: 5 })
  })
})

test('shortWay turns to a plate the shorter way around', () =>
  expect([0, 1, 2, 3, 4].map((index) => shortWay(0, index, 5))).toEqual([0, 1, 2, -2, -1]))

describe('swipeTo', () => {
  test('the plates follow the finger: to the right brings the plate at the left, which is the next one', () => {
    expect(swipeTo(0, 200, 0, 300)).toBe(1)
    expect(swipeTo(0, -200, 0, 300)).toBe(-1)
  })
  test('a small move goes back', () => expect(swipeTo(2, 40, 0, 300)).toBe(2))
  test('a short quick one still turns', () => expect(swipeTo(2, 60, 1.2, 300)).toBe(3))
})
