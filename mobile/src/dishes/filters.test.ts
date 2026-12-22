import { activeCount, dishQuery, noFilters } from './filters'

test('empty filters are left out', () => expect(dishQuery(noFilters, [])).toBe(''))

test('the filters that are set are sent, with the names of the API', () =>
  expect(dishQuery({ ...noFilters, region: 'Asian', cuisineId: '7', maxMinutes: '30', effort: 'Quick', meal: 'Lunch' }, []))
    .toBe('region=Asian&cuisineId=7&maxMinutes=30&effort=Quick&meal=Lunch'))

test('Arabic is encoded', () =>
  expect(dishQuery({ ...noFilters, search: 'كشري & رز' }, []))
    .toBe('search=%D9%83%D8%B4%D8%B1%D9%8A+%26+%D8%B1%D8%B2'))

describe('have', () => {
  test('is sent when the fridge filter is on and there is something in the fridge', () =>
    expect(dishQuery({ ...noFilters, fridge: true }, [3, 5])).toBe('have=3%2C5'))
  test('is left out when the filter is off', () => expect(dishQuery(noFilters, [3, 5])).toBe(''))
  test('is left out when the fridge is empty', () => expect(dishQuery({ ...noFilters, fridge: true }, [])).toBe(''))
})

test('activeCount counts what is in the filter window, not the search or the fridge', () =>
  expect(activeCount({ ...noFilters, search: 'رز', fridge: true, region: 'Asian', meal: 'Lunch' })).toBe(2))
